using Microsoft.AspNetCore.Mvc;
using SecureBackend.Models;
using SecureBackend.Services;


namespace SecureBackend.Controllers;


[ApiController]
[Route("api/agents")]
public class AgentsController : ControllerBase
{
private readonly AgentStore _store;
private readonly VirtualLanService _vlan;


public AgentsController(AgentStore store, VirtualLanService vlan)
{
_store = store;
_vlan = vlan;
}


[HttpGet("list")]
public IActionResult List() => Ok(_store.List().Select(a => new { a.Id, a.Hostname, a.VirtualIp, a.LastSeenUtc }));


[HttpPost("register")] // quick-register helpful for non-SignalR clients
public IActionResult Register([FromBody] RegisterRequest req)
{
var a = _store.GetById(req.AgentId) ?? new Agent { Id = req.AgentId };
a.Hostname = req.Hostname;
_vlan.AssignIpForAgent(a);
_store.AddOrUpdate(a);
return Ok(new { a.Id, a.VirtualIp });
}


public class RegisterRequest { public string AgentId { get; set; } = string.Empty; public string Hostname { get; set; } = string.Empty; }
}

