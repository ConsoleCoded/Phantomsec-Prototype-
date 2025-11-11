namespace SecureBackend.Models;


public class Agent
{
public string Id { get; set; } = Guid.NewGuid().ToString();
public string Hostname { get; set; } = string.Empty;
public string ConnectionId { get; set; } = string.Empty; // SignalR connection id
public string VirtualIp { get; set; } = string.Empty; // e.g. 10.100.0.2
public DateTime LastSeenUtc { get; set; } = DateTime.UtcNow;
}