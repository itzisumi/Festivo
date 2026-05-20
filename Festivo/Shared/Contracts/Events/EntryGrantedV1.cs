namespace Shared.Contracts.Events;

public record EntryGrantedV1(
    Guid TicketId,
    string GateId,
    DateTimeOffset Timestamp
);