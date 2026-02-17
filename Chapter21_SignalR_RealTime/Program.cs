// Chapter 21 — SignalR Real-Time Communication
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSignalR();
var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

// SignalR hub
app.MapHub<NotificationHub>("/hubs/notifications");
app.MapHub<ChatHub>("/hubs/chat");

// REST endpoint that triggers SignalR push
app.MapPost("/api/orders/{id}/paid", async (Guid id, IHubContext<NotificationHub> hub) =>
{
    await hub.Clients.All.SendAsync("OrderPaid", new { OrderId = id, Message = "Your order has been paid!" });
    return Results.Ok();
});

app.Run();

// Notification Hub
public class NotificationHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        Console.WriteLine($"Client connected: {Context.ConnectionId}");
        await Clients.Caller.SendAsync("Connected", new { ConnectionId = Context.ConnectionId });
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? ex)
    {
        Console.WriteLine($"Client disconnected: {Context.ConnectionId}");
        await base.OnDisconnectedAsync(ex);
    }

    public async Task JoinGroup(string groupName)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        await Clients.Group(groupName).SendAsync("UserJoined", Context.ConnectionId);
    }

    public async Task SendToGroup(string groupName, string message)
    {
        await Clients.Group(groupName).SendAsync("ReceiveMessage", new { Sender = Context.ConnectionId, Message = message });
    }
}

// Chat Hub
public class ChatHub : Hub
{
    public async Task SendMessage(string user, string message) =>
        await Clients.All.SendAsync("ReceiveMessage", user, message);

    public async Task SendPrivateMessage(string connectionId, string message) =>
        await Clients.Client(connectionId).SendAsync("PrivateMessage", Context.ConnectionId, message);
}
public partial class Program { }
