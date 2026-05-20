using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using WebApp.DTOs;

namespace WebApp.Services;

public class AccessControlApiClient : ACaller
{
    public AccessControlApiClient(IOptions<ApiOptions> options)
        : base(BuildBaseAddress(options.Value))
    {
    }

    public async Task<ScanResponseDto?> ScanEntry(string ticketCode)
    {
        return await Scan("gates/scan-entry", ticketCode);
    }

    public async Task<ScanResponseDto?> ScanExit(string ticketCode)
    {
        return await Scan("gates/scan-exit", ticketCode);
    }

    private async Task<ScanResponseDto?> Scan(string route, string ticketCode)
    {
        var body = JsonSerializer.Serialize(new
        {
            ticketCode
        });

        var content = new StringContent(body, Encoding.UTF8, "application/json");

        var request = CreateRequest(
            route: route,
            method: HttpMethod.Post,
            content: content
        );

        return await SendRequest<ScanResponseDto>(request);
    }

    private static string BuildBaseAddress(ApiOptions options)
    {
        var baseUrl = options.GatewayBaseUrl.TrimEnd('/');
        return $"{baseUrl}/AccessControlService/";
    }
}
