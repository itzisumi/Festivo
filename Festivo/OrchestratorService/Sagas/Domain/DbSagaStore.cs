using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrchestratorService.Database.Context;
using OrchestratorService.Database.Entities;
using OrchestratorService.Sagas;
using OrchestratorService.Sagas.Status;

namespace OrchestratorService;

public class DbSagaStore : ISagaStore
{
    private readonly IDbContextFactory<Context> _contextFactory;

    public DbSagaStore(IDbContextFactory<Context> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public EntrySagaState? Get(Guid ticketId)
    {
        using var db = _contextFactory.CreateDbContext();
        var entity = db.EntrySagas
            .AsNoTracking()
            .FirstOrDefault(s => s.TicketId == ticketId);

        return entity == null ? null : MapToState(entity);
    }

    public EntrySagaState? FindByCode(string ticketCode)
    {
        using var db = _contextFactory.CreateDbContext();
        var entity = db.EntrySagas
            .AsNoTracking()
            .FirstOrDefault(s => s.TicketCode == ticketCode);

        return entity == null ? null : MapToState(entity);
    }

    public void Save(EntrySagaState saga)
    {
        using var db = _contextFactory.CreateDbContext();
        var exists = db.EntrySagas
            .AsNoTracking()
            .Any(s => s.SagaId == saga.SagaId);

        var entity = MapToEntity(saga);

        if (exists)
            db.EntrySagas.Update(entity);
        else
            db.EntrySagas.Add(entity);

        db.SaveChanges();
    }

    private static EntrySagaState MapToState(EntrySaga entity)
    {
        var status = ParseStatus(entity.Status);

        return new EntrySagaState
        {
            SagaId = entity.SagaId,
            TicketId = entity.TicketId,
            TicketCode = entity.TicketCode,
            Status = status,
            Result = entity.Result,
            StageName = entity.StageName,
            ArtistName = entity.ArtistName,
            CreatedAt = ToOffset(entity.CreatedAt),
            UpdatedAt = ToOffset(entity.UpdatedAt),
            ProcessedEventIds = DeserializeIds(entity.ProcessedEventIds)
        };
    }

    private static EntrySaga MapToEntity(EntrySagaState saga)
    {
        return new EntrySaga
        {
            SagaId = saga.SagaId,
            TicketId = saga.TicketId,
            TicketCode = saga.TicketCode,
            Status = saga.Status.ToString(),
            Result = saga.Result,
            StageName = saga.StageName,
            ArtistName = saga.ArtistName,
            CreatedAt = saga.CreatedAt.UtcDateTime,
            UpdatedAt = saga.UpdatedAt.UtcDateTime,
            ProcessedEventIds = SerializeIds(saga.ProcessedEventIds)
        };
    }

    private static SagaStatus ParseStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
            return SagaStatus.Started;

        return Enum.TryParse(status, true, out SagaStatus parsed)
            ? parsed
            : SagaStatus.Started;
    }

    private static string SerializeIds(HashSet<string> ids)
        => JsonSerializer.Serialize(ids ?? new HashSet<string>());

    private static HashSet<string> DeserializeIds(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return new HashSet<string>();

        try
        {
            return JsonSerializer.Deserialize<HashSet<string>>(value) ?? new HashSet<string>();
        }
        catch
        {
            return new HashSet<string>();
        }
    }

    private static DateTimeOffset ToOffset(DateTime value)
    {
        if (value.Kind == DateTimeKind.Utc)
            return new DateTimeOffset(value);

        var utc = value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value, DateTimeKind.Utc)
            : value.ToUniversalTime();

        return new DateTimeOffset(utc);
    }
}
