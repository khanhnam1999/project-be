using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

[Authorize]
public class NotificationHub : Hub
{
    public async Task SendMessage(string user, string message)
    {
        await Clients.All.SendAsync("ReceiveMessage", user, message);
    }

    public async Task SendToResident(Guid accountId, Guid paymentId, string message)
    {
        // SignalR lấy AccountId từ claim NameIdentifier trong JWT.
        await Clients.User(accountId.ToString())
            .SendAsync("Payment", paymentId, message);
    }

    public async Task SendToManager(string message)
    {
         await Clients.User("Manager").SendAsync("Payment", message);
    }
}
