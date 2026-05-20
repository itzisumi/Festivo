using System.Net.Http.Json;
using System.Text.Json;
using CloudNative.CloudEvents;
using Microsoft.Extensions.Options;
using OrchestratorService.Sagas;
using OrchestratorService.Sagas.Status;
using OrchestratorService.Services;
using Shared.Contracts.Events;
using Shared.Messaging;
using Shared.RabbitMq;

namespace OrchestratorService.Messaging;

public class EntrySagaConsumer : BackgroundService
{
    private readonly RabbitMqOptions _opts;
    private readonly ISagaStore _store;
    private readonly SagaEventPublisher _publisher;
    private readonly CallbackServiceCaller _callbackServiceCaller;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<EntrySagaConsumer> _logger;
    private readonly IRabbitMqConnectionProvider _provider;

    public EntrySagaConsumer(
        IOptions<RabbitMqOptions> opts,
        ISagaStore store,
        SagaEventPublisher publisher,
        CallbackServiceCaller callbackServiceCaller,
        IHttpClientFactory httpClientFactory,
        ILogger<EntrySagaConsumer> logger,
        IRabbitMqConnectionProvider provider)
    {
        _opts = opts.Value;
        _store = store;
        _publisher = publisher;
        _callbackServiceCaller = callbackServiceCaller;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _provider = provider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var caller = new RabbitMqCaller<CloudEvent>(_provider, _opts);

        caller.SetCustomDeserialize(CloudEventJson.Deserialize);

        await caller.ActivatedReceiver((cloudEvent, o, e) =>
        {
            if (cloudEvent?.Type == null)
                return true;

            try
            {
                switch (cloudEvent.Type)
                {
                    case EventTypes.TicketPurchasedV1:
                        HandleTicketPurchased(cloudEvent);
                        break;
                    case EventTypes.EntryGrantedV1:
                        HandleEntryGranted(cloudEvent);
                        break;
                    case EventTypes.EntryDeniedV1:
                        HandleEntryDenied(cloudEvent);
                        break;
                    case EventTypes.TicketRefundedV1:
                        HandleTicketRefunded(cloudEvent);
                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Saga event handling failed for {EventType}", cloudEvent.Type);
            }

            return true;
        });
    }

    private void HandleTicketPurchased(CloudEvent cloudEvent)
    {
        var data = CloudEventJson.GetData<TicketPurchasedV1>(cloudEvent);

        var existing = _store.Get(data.TicketId);
        if (existing != null)
        {
            if (!TryMarkProcessed(existing, cloudEvent.Id))
                return;

            existing.UpdatedAt = DateTimeOffset.UtcNow;
            _store.Save(existing);
            _logger.LogInformation(
                "Saga duplicate ticket purchase ignored. TicketId={TicketId} SagaId={SagaId}",
                existing.TicketId,
                existing.SagaId);
            return;
        }

        var saga = new EntrySagaState
        {
            SagaId = Guid.NewGuid(),
            TicketId = data.TicketId,
            TicketCode = data.TicketCode,
            Status = SagaStatus.Started,
            CreatedAt = data.PurchasedAt,
            UpdatedAt = data.PurchasedAt
        };

        var enrichedInfo = ResolveEnrichedInfo(data.TicketCode, null);
        saga.ArtistName = enrichedInfo.artistName;
        saga.StageName = enrichedInfo.stageName;

        TryMarkProcessed(saga, cloudEvent.Id);
        _store.Save(saga);

        _logger.LogInformation(
            "Saga started. SagaId={SagaId} TicketId={TicketId} TicketCode={TicketCode}",
            saga.SagaId,
            saga.TicketId,
            saga.TicketCode);

        _publisher.PublishSagaStartedAsync(saga).GetAwaiter().GetResult();
    }

    private void HandleEntryGranted(CloudEvent cloudEvent)
    {
        var saga = ResolveSaga(cloudEvent);
        if (saga == null)
        {
            _logger.LogWarning("EntryGranted without saga correlation. EventId={EventId}", cloudEvent.Id);
            return;
        }

        if (!TryMarkProcessed(saga, cloudEvent.Id))
            return;

        if (IsTerminal(saga.Status))
        {
            _logger.LogInformation(
                "Saga ignored EntryGranted because already terminal. SagaId={SagaId} Status={Status}",
                saga.SagaId,
                saga.Status);
            return;
        }

        saga.Status = SagaStatus.EntryGranted;
        saga.Result = "EntryGranted";
        saga.UpdatedAt = DateTimeOffset.UtcNow;
        EnsureEnrichedInfo(saga);
        _store.Save(saga);

        _logger.LogInformation(
            "Saga step completed: EntryValidation=Granted. SagaId={SagaId} TicketId={TicketId}",
            saga.SagaId,
            saga.TicketId);

        _publisher.PublishStepCompletedAsync(saga, "EntryValidation", "Granted").GetAwaiter().GetResult();
        _publisher.PublishCompletedAsync(saga, "EntryGranted").GetAwaiter().GetResult();

        saga.Status = SagaStatus.Completed;
        saga.Result = "EntryGranted";
        saga.UpdatedAt = DateTimeOffset.UtcNow;
        _store.Save(saga);

        _logger.LogInformation(
            "Saga completed (EntryGranted). SagaId={SagaId} TicketId={TicketId}",
            saga.SagaId,
            saga.TicketId);
    }

    private void HandleEntryDenied(CloudEvent cloudEvent)
    {
        var saga = ResolveSaga(cloudEvent);
        if (saga == null)
        {
            _logger.LogWarning("EntryDenied without saga correlation. EventId={EventId}", cloudEvent.Id);
            return;
        }

        if (!TryMarkProcessed(saga, cloudEvent.Id))
            return;

        if (IsTerminal(saga.Status))
        {
            _logger.LogInformation(
                "Saga ignored EntryDenied because already terminal. SagaId={SagaId} Status={Status}",
                saga.SagaId,
                saga.Status);
            return;
        }

        var reason = GetReason(cloudEvent) ?? "Entry denied";
        var isSystem = IsSystemReason(reason);

        saga.Status = isSystem ? SagaStatus.EntryDeniedSystem : SagaStatus.Failed;
        saga.UpdatedAt = DateTimeOffset.UtcNow;
        EnsureEnrichedInfo(saga);
        _store.Save(saga);

        _logger.LogInformation(
            "Saga step completed: EntryValidation={Outcome}. SagaId={SagaId} TicketId={TicketId} Reason={Reason}",
            isSystem ? "DeniedSystem" : "Denied",
            saga.SagaId,
            saga.TicketId,
            reason);

        _publisher.PublishStepCompletedAsync(
            saga,
            "EntryValidation",
            isSystem ? "DeniedSystem" : "Denied"
        ).GetAwaiter().GetResult();

        if (!isSystem)
        {
            saga.Result = "Failed";
            saga.UpdatedAt = DateTimeOffset.UtcNow;
            _store.Save(saga);

            _publisher.PublishFailedAsync(saga, reason).GetAwaiter().GetResult();
            _logger.LogInformation(
                "Saga failed (non-system denial). SagaId={SagaId} TicketId={TicketId}",
                saga.SagaId,
                saga.TicketId);
            return;
        }

        var refundOk = RequestRefund(saga, reason);
        if (!refundOk)
        {
            saga.Status = SagaStatus.Failed;
            saga.Result = "FailedRefundRequest";
            saga.UpdatedAt = DateTimeOffset.UtcNow;
            _store.Save(saga);

            _publisher.PublishFailedAsync(saga, "Refund request failed").GetAwaiter().GetResult();
            _logger.LogInformation(
                "Saga failed (refund request failed). SagaId={SagaId} TicketId={TicketId}",
                saga.SagaId,
                saga.TicketId);
            return;
        }

        saga.Status = SagaStatus.RefundRequested;
        saga.UpdatedAt = DateTimeOffset.UtcNow;
        _store.Save(saga);

        _logger.LogInformation(
            "Saga compensation requested: TicketRefund. SagaId={SagaId} TicketId={TicketId}",
            saga.SagaId,
            saga.TicketId);
    }

    private void HandleTicketRefunded(CloudEvent cloudEvent)
    {
        var data = CloudEventJson.GetData<TicketRefundedV1>(cloudEvent);

        var saga = _store.Get(data.TicketId) ?? _store.FindByCode(data.TicketCode);
        if (saga == null)
        {
            _logger.LogWarning("TicketRefunded without saga correlation. EventId={EventId}", cloudEvent.Id);
            return;
        }

        if (!TryMarkProcessed(saga, cloudEvent.Id))
            return;

        if (IsTerminal(saga.Status))
        {
            _logger.LogInformation(
                "Saga ignored TicketRefunded because already terminal. SagaId={SagaId} Status={Status}",
                saga.SagaId,
                saga.Status);
            return;
        }

        saga.Status = SagaStatus.Refunded;
        saga.Result = "Refunded";
        saga.UpdatedAt = DateTimeOffset.UtcNow;
        EnsureEnrichedInfo(saga);
        _store.Save(saga);

        _logger.LogInformation(
            "Saga compensated: TicketRefund. SagaId={SagaId} TicketId={TicketId} Reason={Reason}",
            saga.SagaId,
            saga.TicketId,
            data.Reason);

        _publisher.PublishCompensatedAsync(saga, "TicketRefund", data.Reason).GetAwaiter().GetResult();
        _publisher.PublishCompletedAsync(saga, "Refunded").GetAwaiter().GetResult();

        saga.Status = SagaStatus.Completed;
        saga.Result = "Refunded";
        saga.UpdatedAt = DateTimeOffset.UtcNow;
        _store.Save(saga);

        _logger.LogInformation(
            "Saga completed (Refunded). SagaId={SagaId} TicketId={TicketId}",
            saga.SagaId,
            saga.TicketId);
    }

    private bool RequestRefund(EntrySagaState saga, string reason)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("TicketService");
            var payload = new RefundRequest(saga.TicketId, saga.TicketCode, reason);
            var response = client.PostAsJsonAsync("tickets/refund", payload).GetAwaiter().GetResult();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Refund request failed with status {Status}", response.StatusCode);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Refund request failed");
            return false;
        }
    }

    private EntrySagaState? ResolveSaga(CloudEvent cloudEvent)
    {
        // Correlation: TicketId when present, fallback to TicketCode/subject.
        if (TryGetTicketId(cloudEvent, out var ticketId))
        {
            var byId = _store.Get(ticketId);
            if (byId != null)
                return byId;
        }

        var code = GetTicketCode(cloudEvent);
        if (!string.IsNullOrWhiteSpace(code))
            return _store.FindByCode(code);

        return null;
    }

    private void EnsureEnrichedInfo(EntrySagaState saga)
    {
        if (HasValidEnrichedInfo(saga))
        {
            return;
        }

        var enriched = ResolveEnrichedInfo(saga.TicketCode, saga);
        saga.ArtistName = enriched.artistName;
        saga.StageName = enriched.stageName;
    }

    private EnrichedInfo ResolveEnrichedInfo(string ticketCode, EntrySagaState? existingSaga)
    {
        var fallback = new EnrichedInfo(
            existingSaga?.ArtistName ?? "Unknown Artist",
            existingSaga?.StageName ?? "Unknown Stage"
        );

        try
        {
            var info = _callbackServiceCaller
                .GetEnrichedInfoAsync(ticketCode, CancellationToken.None)
                .GetAwaiter()
                .GetResult();

            if (info == null ||
                string.IsNullOrWhiteSpace(info.artistName) ||
                string.IsNullOrWhiteSpace(info.stageName))
            {
                _logger.LogWarning("Callback enrichment returned empty payload for ticketCode {TicketCode}", ticketCode);
                return fallback;
            }

            return info;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Callback enrichment failed for ticketCode {TicketCode}", ticketCode);
            return fallback;
        }
    }

    private static bool HasValidEnrichedInfo(EntrySagaState saga)
    {
        return !string.IsNullOrWhiteSpace(saga.ArtistName) &&
               !string.IsNullOrWhiteSpace(saga.StageName) &&
               !string.Equals(saga.ArtistName, "Unknown Artist", StringComparison.OrdinalIgnoreCase) &&
               !string.Equals(saga.StageName, "Unknown Stage", StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryMarkProcessed(EntrySagaState saga, string? eventId)
    {
        if (string.IsNullOrWhiteSpace(eventId))
            return true;

        lock (saga.ProcessedEventIds)
        {
            return saga.ProcessedEventIds.Add(eventId);
        }
    }

    private static bool TryGetTicketId(CloudEvent cloudEvent, out Guid ticketId)
    {
        ticketId = Guid.Empty;

        if (cloudEvent.Data is JsonElement json)
        {
            if (TryGetGuidProperty(json, "TicketId", out ticketId))
                return true;
            if (TryGetGuidProperty(json, "ticketId", out ticketId))
                return true;
        }

        return Guid.TryParse(cloudEvent.Subject, out ticketId);
    }

    private static string? GetTicketCode(CloudEvent cloudEvent)
    {
        if (cloudEvent.Data is JsonElement json)
        {
            if (TryGetStringProperty(json, "TicketCode", out var code))
                return code;
            if (TryGetStringProperty(json, "ticketCode", out code))
                return code;
        }

        return string.IsNullOrWhiteSpace(cloudEvent.Subject) ? null : cloudEvent.Subject;
    }

    private static string? GetReason(CloudEvent cloudEvent)
    {
        if (cloudEvent.Data is not JsonElement json)
            return null;

        if (TryGetStringProperty(json, "Reason", out var reason))
            return reason;
        if (TryGetStringProperty(json, "reason", out reason))
            return reason;

        return null;
    }

    private static bool TryGetGuidProperty(JsonElement json, string name, out Guid value)
    {
        value = Guid.Empty;

        if (json.ValueKind != JsonValueKind.Object)
            return false;

        if (!json.TryGetProperty(name, out var prop))
            return false;

        if (prop.ValueKind != JsonValueKind.String)
            return false;

        return Guid.TryParse(prop.GetString(), out value);
    }

    private static bool TryGetStringProperty(JsonElement json, string name, out string value)
    {
        value = "";

        if (json.ValueKind != JsonValueKind.Object)
            return false;

        if (!json.TryGetProperty(name, out var prop))
            return false;

        value = prop.GetString() ?? "";
        return !string.IsNullOrWhiteSpace(value);
    }

    private static bool IsSystemReason(string reason)
        => reason.StartsWith("SYSTEM:", StringComparison.OrdinalIgnoreCase);

    private static bool IsTerminal(SagaStatus status)
        => status is SagaStatus.Completed or SagaStatus.Failed;

    private record RefundRequest(Guid TicketId, string TicketCode, string Reason);
}
