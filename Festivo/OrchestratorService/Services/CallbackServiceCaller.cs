namespace OrchestratorService.Services;

public class CallbackServiceCaller
{
    private readonly HttpClient _client;
    private readonly ILogger<CallbackServiceCaller> _logger;

    public CallbackServiceCaller(HttpClient client, ILogger<CallbackServiceCaller> logger)
    {
        _client = client;
        _logger = logger;
    }

    public async Task<EnrichedInfo?> GetEnrichedInfoAsync(string ticketCode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(ticketCode))
        {
            return null;
        }

        try
        {
            var escapedCode = Uri.EscapeDataString(ticketCode);
            using var response = await _client.GetAsync($"api/enriched-info/{escapedCode}", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "CallbackService returned {StatusCode} for ticketCode {TicketCode}",
                    response.StatusCode,
                    ticketCode
                );
                return null;
            }

            return await response.Content.ReadFromJsonAsync<EnrichedInfo>(cancellationToken: cancellationToken);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "CallbackService timeout for ticketCode {TicketCode}", ticketCode);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "CallbackService call failed for ticketCode {TicketCode}", ticketCode);
            return null;
        }
    }
}