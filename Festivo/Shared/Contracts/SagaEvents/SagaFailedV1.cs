namespace Shared.Contracts.SagaEvents;

public record SagaFailedV1(
    Guid SagaId,
    Guid TicketId,
    string Error,
    DateTimeOffset FailedAt
);