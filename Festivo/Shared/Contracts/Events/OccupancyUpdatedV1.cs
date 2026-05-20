namespace Shared.Contracts.Events;

public record OccupancyUpdatedV1(
    string StageId,
    int CurrentOccupancy,
    int Capacity,
    DateTimeOffset Timestamp
);