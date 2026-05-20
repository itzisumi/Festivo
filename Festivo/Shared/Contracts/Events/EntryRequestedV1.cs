namespace Shared.Contracts.Events;

public record EntryRequestedV1(
    Guid TicketId,
    string TicketCode,
    string GateId,
    DateTimeOffset RequestedAt
);