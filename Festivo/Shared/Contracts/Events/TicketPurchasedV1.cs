namespace Shared.Contracts.Events;

public record TicketPurchasedV1(
    Guid TicketId,
    string TicketCode,
    DateTimeOffset PurchasedAt
);