namespace Shared.Contracts.Events;

public record ExitGrantedV1(
    string TicketCode,
    string GateId,
    DateTimeOffset GrantedAt
);