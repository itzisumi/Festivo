namespace Shared.Contracts.Events;

public record EntryDeniedV1(
    Guid TicketId,
    string GateId,
    string Reason,
    DateTimeOffset Timestamp
);