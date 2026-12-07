using System.ComponentModel.DataAnnotations.Schema;

namespace EuroTrade.Infrastructure.Persistence.Outbox;

public sealed class OutboxMessage
{
    public Guid Id { get; set; }

    public string MessageType { get; set; } = null!;

    public string Payload { get; set; } = null!;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? PublishedAt { get; set; }

    public int AttemptCount { get; set; }

    public DateTimeOffset? LastAttemptAt { get; set; }

    public DateTimeOffset? NextAttemptAt { get; set; }

    public string? LastError { get; set; }

    public DateTimeOffset? FailedAt { get; set; }

    // Retained for compatibility with existing consumers.
    [NotMapped]
    public string? Error
    {
        get => LastError;
        set => LastError = value;
    }

    public string? TraceParent { get; set; }

    public string? TraceState { get; set; }
}