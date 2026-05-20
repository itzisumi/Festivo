namespace Shared.Contracts.Events;

public record TicketRefundedV1(
    Guid TicketId,
    string TicketCode,
    DateTimeOffset RefundedAt,
    string Reason
);