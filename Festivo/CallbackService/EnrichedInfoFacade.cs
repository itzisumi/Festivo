using System.Net.Http.Json;

namespace CallbackService;

public interface IEnrichedInfoFacade
{
    Task<EnrichedInfo> GetEnrichedInfoAsync(string ticketCode, CancellationToken cancellationToken);
}

public class EnrichedInfoFacade : IEnrichedInfoFacade
{
    private static readonly EnrichedInfo Unknown = new("Unknown Artist", "Unknown Stage");

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<EnrichedInfoFacade> _logger;

    public EnrichedInfoFacade(IHttpClientFactory httpClientFactory, ILogger<EnrichedInfoFacade> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<EnrichedInfo> GetEnrichedInfoAsync(string ticketCode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(ticketCode))
        {
            return Unknown;
        }

        try
        {
            var client = _httpClientFactory.CreateClient("ScheduleService");
            var escapedTicketCode = Uri.EscapeDataString(ticketCode);
            using var response = await client.GetAsync(
                $"api/schedule/enriched-info/{escapedTicketCode}",
                cancellationToken
            );

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "ScheduleService returned {StatusCode} for ticketCode {TicketCode}",
                    response.StatusCode,
                    ticketCode
                );
                return Unknown;
            }

            var info = await response.Content.ReadFromJsonAsync<EnrichedInfo>(cancellationToken: cancellationToken);
            if (info == null ||
                string.IsNullOrWhiteSpace(info.artistName) ||
                string.IsNullOrWhiteSpace(info.stageName))
            {
                _logger.LogWarning("ScheduleService returned invalid enrichment payload for {TicketCode}", ticketCode);
                return Unknown;
            }

            return info;
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "ScheduleService timeout for ticketCode {TicketCode}", ticketCode);
            return Unknown;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ScheduleService call failed for ticketCode {TicketCode}", ticketCode);
            return Unknown;
        }
    }
}
