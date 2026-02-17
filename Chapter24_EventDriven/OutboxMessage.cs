// Chapter 24 — Event-Driven Architecture: Outbox + Inbox + Integration Events
namespace Chapter24;

// ── Outbox Message ─────────────────────────────────────────
public class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Type { get; set; } = "";
    public string Payload { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
    public string? Error { get; set; }
    public int RetryCount { get; set; }
    public bool IsProcessed => ProcessedAt.HasValue;
}

// ── Inbox Message ──────────────────────────────────────────
public class InboxMessage
{
    public Guid Id { get; set; }
    public string Type { get; set; } = "";
    public string Payload { get; set; } = "";
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
    public bool IsDuplicate => ProcessedAt.HasValue;
}

// ── Integration Events ─────────────────────────────────────
public record OrderPaidIntegrationEvent(Guid OrderId, Guid CustomerId, decimal Amount, string Currency, DateTime PaidAt);
public record OrderCreatedIntegrationEvent(Guid OrderId, Guid CustomerId, decimal Total, DateTime CreatedAt);
public record PaymentFailedIntegrationEvent(Guid OrderId, string Reason, DateTime FailedAt);
