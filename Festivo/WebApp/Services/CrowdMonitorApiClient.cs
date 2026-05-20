using Microsoft.Extensions.Options;
using WebApp.DTOs;

namespace WebApp.Services;

public class CrowdMonitorApiClient : ACaller
{
    public CrowdMonitorApiClient(IOptions<ApiOptions> options)
        : base(BuildBaseAddress(options.Value))
    {
    }

    public async Task<StageOccupancyDto?> GetStageState(string stageId)
    {
        var normalizedStageId = stageId.Trim();
        var encodedStageId = Uri.EscapeDataString(normalizedStageId);

        var request = CreateRequest(
            route: $"crowd/stages/{encodedStageId}",
            method: HttpMethod.Get
        );

        return await SendRequest<StageOccupancyDto>(request);
    }

    private static string BuildBaseAddress(ApiOptions options)
    {
        var baseUrl = options.GatewayBaseUrl.TrimEnd('/');
        return $"{baseUrl}/CrowdMonitorService/";
    }
}
