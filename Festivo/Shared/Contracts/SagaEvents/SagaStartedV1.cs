namespace Shared.Contracts.SagaEvents;

public record SagaStartedV1(
    Guid SagaId,
    Guid TicketId,
    string TicketCode,
    DateTimeOffset StartedAt
);