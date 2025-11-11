using SecureBackend.Models;


namespace SecureBackend.Services;


public class VirtualLanService
{
private readonly string _subnetBase = "10.100.0.";
private int _next = 2; // start at .2
private readonly object _lock = new();


public string AssignIpForAgent(Agent agent)
{
lock (_lock)
{
if (!string.IsNullOrEmpty(agent.VirtualIp)) return agent.VirtualIp;
var ip = _subnetBase + _next++;
agent.VirtualIp = ip;
return ip;
}
}
}