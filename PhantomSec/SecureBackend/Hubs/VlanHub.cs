    using Microsoft.AspNetCore.SignalR;
    using SecureBackend.Services;
    using SecureBackend.Models;
    using System;
    using System.Linq;
    using System.Threading.Tasks;

    namespace SecureBackend.Hubs
    {
        public class VlanHub : Hub
        {
            private readonly AgentStore _store;
            private readonly VirtualLanService _vlan;

            public VlanHub(AgentStore store, VirtualLanService vlan)
            {
                _store = store;
                _vlan = vlan;
            }

            // Called by client after establishing connection to register itself
            public async Task RegisterAgent(string agentId, string hostname)
            {
                // Check if this agentId is already connected with a DIFFERENT ConnectionId
                var existing = _store.GetById(agentId);
                if (existing != null && existing.ConnectionId != Context.ConnectionId)
                {
                    // Agent ID already in use by another connection - reject registration
                    await Clients.Caller.SendAsync("RegistrationFailed", 
                        $"Agent ID '{agentId}' is already in use by another connection. Please choose a different ID.");
                    
                    // Log the rejection
                    Console.WriteLine($"⚠️ Registration rejected: Agent ID '{agentId}' already in use by connection {existing.ConnectionId}");
                    return;
                }

                // Either new agent or reconnecting with same ConnectionId
                var a = existing ?? new Agent { Id = agentId };
                a.Hostname = hostname;
                a.ConnectionId = Context.ConnectionId;
                a.LastSeenUtc = DateTime.UtcNow;

                // Assign virtual IP if not present
                _vlan.AssignIpForAgent(a);
                _store.AddOrUpdate(a);

                // Log successful registration
                Console.WriteLine($"✅ Agent registered: {agentId} ({hostname}) - Virtual IP: {a.VirtualIp} - ConnectionId: {Context.ConnectionId}");

                // Inform client of assigned IP
                await Clients.Caller.SendAsync("AssignedIp", a.VirtualIp);

                // Broadcast agent list update to all clients
                await Clients.All.SendAsync("AgentUpdated", new 
                { 
                    a.Id, 
                    a.Hostname, 
                    a.VirtualIp, 
                    a.LastSeenUtc 
                });
            }

            // Clients send a packet targeted to a virtual IP. Backend routes to the right connection.
            public async Task SendPacket(string toVirtualIp, string payload)
            {
                var sender = _store.GetByConnection(Context.ConnectionId);
                var target = _store.List().FirstOrDefault(x => x.VirtualIp == toVirtualIp);
                
                if (target == null)
                {
                    await Clients.Caller.SendAsync("DeliveryFailed", toVirtualIp);
                    Console.WriteLine($"❌ Packet delivery failed: No agent with Virtual IP {toVirtualIp}");
                    return;
                }

                // Forward payload to target - Send as separate parameters instead of object
                string fromIp = sender?.VirtualIp ?? "Unknown";
                await Clients.Client(target.ConnectionId).SendAsync("ReceivePacket", fromIp, payload);

                // Log packet routing
                Console.WriteLine($"📤 Packet routed: {fromIp} → {toVirtualIp}");

                // Optional: ACK back to sender
                await Clients.Caller.SendAsync("Delivered", toVirtualIp);
            }

            public override Task OnDisconnectedAsync(Exception? exception)
            {
                var agent = _store.GetByConnection(Context.ConnectionId);
                
                if (agent != null)
                {
                    Console.WriteLine($"👋 Agent disconnected: {agent.Id} ({agent.VirtualIp})");
                    _store.RemoveConnection(Context.ConnectionId);
                    _ = Clients.All.SendAsync("AgentDisconnected", Context.ConnectionId);
                }
                
                return base.OnDisconnectedAsync(exception);
            }
        }
    }