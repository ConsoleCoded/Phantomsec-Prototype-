using SecureBackend.Models;


namespace SecureBackend.Services;


public class AgentStore
{
private readonly Dictionary<string, Agent> _byId = new();
private readonly Dictionary<string, Agent> _byConnection = new();
private readonly object _lock = new();


public void AddOrUpdate(Agent a)
{
lock (_lock)
{
_byId[a.Id] = a;
if (!string.IsNullOrEmpty(a.ConnectionId))
_byConnection[a.ConnectionId] = a;
}
}


public Agent? GetById(string id)
{
lock (_lock) { return _byId.TryGetValue(id, out var a) ? a : null; }
}


public Agent? GetByConnection(string connectionId)
{
lock (_lock) { return _byConnection.TryGetValue(connectionId, out var a) ? a : null; }
}


public IEnumerable<Agent> List()
{
lock (_lock) { return _byId.Values.ToList(); }
}


public void RemoveConnection(string connectionId)
{
lock (_lock)
{
if (_byConnection.TryGetValue(connectionId, out var a))
{
a.ConnectionId = string.Empty;
_byConnection.Remove(connectionId);
_byId[a.Id] = a;
}
}
}
}