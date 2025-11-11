using Microsoft.AspNetCore.SignalR.Client;
using System;
using System.Threading.Tasks;

namespace SampleAgent
{
    class Program
    {
        private static HubConnection? _connection;
        private static string? _agentId;
        private static string? _assignedVirtualIp;
        private static bool _isRunning = true;

        static async Task Main(string[] args)
        {
            Console.WriteLine("╔═══════════════════════════════════════════════════════════╗");
            Console.WriteLine("║         🔌 PhantomSec Virtual LAN Agent                   ║");
            Console.WriteLine("║         Connecting to SecureBackend...                    ║");
            Console.WriteLine("╚═══════════════════════════════════════════════════════════╝");
            Console.WriteLine();

            // Generate unique Agent ID
            _agentId = args.Length > 0 ? args[0] : $"Agent-{Guid.NewGuid().ToString()[..8]}";
            Console.WriteLine($"🆔 Agent ID: {_agentId}");

            // Build SignalR connection
            var hubUrl = "https://strips-steam-bumper-owners.trycloudflare.com/vlanhub";
            _connection = new HubConnectionBuilder()
                .WithUrl(hubUrl)
                .WithAutomaticReconnect(new[] { TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5) })
                .Build();

            // Register event handlers safely
            SetupEventHandlers(_connection);

            // Connect to the hub
            await ConnectToHub();

            // Keep the agent running and handle user commands
            await RunAgentLoop();
        }

        /// <summary>
        /// Setup SignalR event handlers for receiving messages from the hub
        /// </summary>
        private static void SetupEventHandlers(HubConnection connection)
        {
            // Handle virtual IP assignment
            connection.On<string>("AssignedIp", (virtualIp) =>
            {
                _assignedVirtualIp = virtualIp;
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"\n✅ Virtual IP Assigned: {virtualIp}");
                Console.ResetColor();
                Console.WriteLine($"📍 You can now send/receive packets on the Virtual LAN");
                Console.WriteLine();
                ShowCommands();
            });

            // Handle registration failure - NEW HANDLER
            connection.On<string>("RegistrationFailed", (message) =>
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n❌ Registration Failed: {message}");
                Console.ResetColor();
                Console.WriteLine("Please restart the agent with a unique Agent ID.");
                Console.WriteLine("Example: SampleAgent.exe MyUniqueAgentName");
                Console.WriteLine("\nPress any key to exit...");
                Console.ReadKey();
                Environment.Exit(1);
            });

            // Handle incoming packets from other agents
            connection.On<string, string>("ReceivePacket", (fromIp, payload) =>
            {
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine($"\n📨 Packet Received:");
                Console.WriteLine($"   From: {fromIp}");
                Console.WriteLine($"   To: {_assignedVirtualIp}");
                Console.WriteLine($"   Message: {payload}");
                Console.ResetColor();
                Console.Write("\n> ");
            });

            // Handle delivery confirmation
            connection.On<string>("Delivered", (targetIp) =>
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"✅ Packet delivered to {targetIp}");
                Console.ResetColor();
            });

            // Handle delivery failure
            connection.On<string>("DeliveryFailed", (targetIp) =>
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"❌ Failed to deliver packet to {targetIp} - Agent not found");
                Console.ResetColor();
            });

            // Handle agent updates broadcast
            connection.On<dynamic>("AgentUpdated", (agentInfo) =>
            {
                // Optional: Log when other agents join/update
                // Uncomment if you want to see other agents connecting
                /*
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"\n🔔 Agent Updated: {agentInfo.Id} ({agentInfo.VirtualIp})");
                Console.ResetColor();
                */
            });

            // Handle agent disconnections
            connection.On<string>("AgentDisconnected", (connectionId) =>
            {
                // Optional: Log when agents disconnect
                /*
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"\n👋 Agent disconnected: {connectionId}");
                Console.ResetColor();
                */
            });

            // Handle connection errors
            connection.Closed += async (error) =>
            {
                if (error != null)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"\n❌ Connection lost: {error.Message}");
                    Console.ResetColor();
                }

                Console.WriteLine("🔄 Attempting to reconnect...");
                await Task.Delay(2000);
            };

            // Handle successful reconnection
            connection.Reconnecting += (error) =>
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"\n⚠️ Connection interrupted. Reconnecting...");
                Console.ResetColor();
                return Task.CompletedTask;
            };

            connection.Reconnected += async (connectionId) =>
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"\n✅ Reconnected! Connection ID: {connectionId}");
                Console.ResetColor();

                // Re-register after reconnection
                await RegisterAgent(Environment.MachineName);
            };
        }

        /// <summary>
        /// Connect to the SignalR hub
        /// </summary>
        private static async Task ConnectToHub()
        {
            try
            {
                Console.WriteLine("🔗 Connecting to hub...");
                await _connection!.StartAsync();

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"✅ Connected! Connection ID: {_connection.ConnectionId}");
                Console.ResetColor();

                // Register this agent with the hub
                await RegisterAgent(Environment.MachineName);
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"❌ Failed to connect: {ex.Message}");
                Console.ResetColor();
                Console.WriteLine("Press any key to exit...");
                Console.ReadKey();
                Environment.Exit(1);
            }
        }

        /// <summary>
        /// Register this agent with the VlanHub
        /// </summary>
        private static async Task RegisterAgent(string hostname)
        {
            try
            {
                Console.WriteLine($"📝 Registering agent: {_agentId}...");
                await _connection!.InvokeAsync("RegisterAgent", _agentId, hostname);
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"❌ Registration failed: {ex.Message}");
                Console.ResetColor();
            }
        }

        /// <summary>
        /// Main agent loop - handles user input and commands
        /// </summary>
        private static async Task RunAgentLoop()
        {
            while (_isRunning)
            {
                Console.Write("> ");
                var input = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(input))
                    continue;

                var parts = input.Split(' ', 2);
                var command = parts[0].ToLower();

                switch (command)
                {
                    case "send":
                        if (parts.Length < 2)
                        {
                            Console.WriteLine("⚠️ Usage: send <target_ip> <message>");
                            Console.WriteLine("   Example: send 10.0.0.3 Hello from agent!");
                        }
                        else
                        {
                            await HandleSendCommand(parts[1]);
                        }
                        break;

                    case "status":
                        ShowStatus();
                        break;

                    case "help":
                        ShowCommands();
                        break;

                    case "clear":
                        Console.Clear();
                        Console.WriteLine($"🆔 Agent ID: {_agentId}");
                        if (!string.IsNullOrEmpty(_assignedVirtualIp))
                            Console.WriteLine($"📍 Virtual IP: {_assignedVirtualIp}");
                        break;

                    case "exit":
                    case "quit":
                        await DisconnectAgent();
                        _isRunning = false;
                        break;

                    default:
                        Console.WriteLine($"❓ Unknown command: {command}");
                        Console.WriteLine("   Type 'help' for available commands");
                        break;
                }
            }
        }

        /// <summary>
        /// Handle the send packet command
        /// </summary>
        private static async Task HandleSendCommand(string args)
        {
            if (string.IsNullOrEmpty(_assignedVirtualIp))
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("⚠️ No virtual IP assigned yet. Wait for registration to complete.");
                Console.ResetColor();
                return;
            }

            var parts = args.Split(' ', 2);
            if (parts.Length < 2)
            {
                Console.WriteLine("⚠️ Usage: send <target_ip> <message>");
                return;
            }

            var targetIp = parts[0];
            var message = parts[1];

            try
            {
                Console.WriteLine($"📤 Sending packet to {targetIp}...");
                await _connection!.InvokeAsync("SendPacket", targetIp, message);
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"❌ Failed to send packet: {ex.Message}");
                Console.ResetColor();
            }
        }

        /// <summary>
        /// Show current agent status
        /// </summary>
        private static void ShowStatus()
        {
            Console.WriteLine("\n╔════════════════════════════════════════╗");
            Console.WriteLine("║          Agent Status                  ║");
            Console.WriteLine("╚════════════════════════════════════════╝");
            Console.WriteLine($"🆔 Agent ID: {_agentId}");
            Console.WriteLine($"🔗 Connection: {(_connection?.State == HubConnectionState.Connected ? "✅ Connected" : "❌ Disconnected")}");
            Console.WriteLine($"📍 Virtual IP: {_assignedVirtualIp ?? "❌ Not assigned"}");
            Console.WriteLine($"🆔 Connection ID: {_connection?.ConnectionId ?? "N/A"}");
            Console.WriteLine();
        }

        /// <summary>
        /// Show available commands
        /// </summary>
        private static void ShowCommands()
        {
            Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║                  Available Commands                        ║");
            Console.WriteLine("╠════════════════════════════════════════════════════════════╣");
            Console.WriteLine("║  send <ip> <message>  - Send packet to another agent       ║");
            Console.WriteLine("║  status               - Show agent status                  ║");
            Console.WriteLine("║  help                 - Show this help message             ║");
            Console.WriteLine("║  clear                - Clear the console                  ║");
            Console.WriteLine("║  exit/quit            - Disconnect and exit                ║");
            Console.WriteLine("╚════════════════════════════════════════════════════════════╝");
            Console.WriteLine();
            Console.WriteLine("📝 Example: send 10.0.0.2 Hello from the Virtual LAN!");
            Console.WriteLine();
        }

        /// <summary>
        /// Gracefully disconnect the agent
        /// </summary>
        private static async Task DisconnectAgent()
        {
            if (_connection?.State == HubConnectionState.Connected)
            {
                Console.WriteLine("👋 Disconnecting from hub...");

                try
                {
                    await _connection.StopAsync();
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine("✅ Disconnected successfully!");
                    Console.ResetColor();
                }
                catch (Exception ex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"⚠️ Error during disconnect: {ex.Message}");
                    Console.ResetColor();
                }
            }

            if (_connection != null)
                await _connection.DisposeAsync();
        }
    }
}