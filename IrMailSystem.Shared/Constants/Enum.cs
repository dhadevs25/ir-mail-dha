namespace IrMailSystem.Shared.Constants.Enum;

public enum ExecutionStatus
{
    Pending,
    Queued,
    Running,
    Completed,
    PartiallyFailed,
    Failed,
    Stopped,
    Canceled
}

public enum ExecutionMode
{
    Immediate,
    Scheduled
}

public enum EmailStatus
{
    Pending,
    Sending,
    Success,
    Failed,
    Skipped
}