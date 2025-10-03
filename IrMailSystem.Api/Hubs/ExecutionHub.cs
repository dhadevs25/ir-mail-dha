using Microsoft.AspNetCore.SignalR;

public class ExecutionHub : Hub
{
    public Task JoinExecutionGroup(int executionId)
        => Groups.AddToGroupAsync(Context.ConnectionId, $"exec:{executionId}");

    public Task LeaveExecutionGroup(int executionId)
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, $"exec:{executionId}");
}
