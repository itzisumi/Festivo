using Microsoft.Extensions.Options;
using WebApp.DTOs;

namespace WebApp.Services;

public class TicketApiClient : ACaller
{
    public TicketApiClient(IOptions<ApiOptions> options)
        : base(BuildBaseAddress(options.Value))
    {
    }

    public async Task<TicketPurchaseResponseDto?> PurchaseTicket()
    {
        var request = CreateRequest(
            route: "tickets/purchase",
            method: HttpMethod.Post
        );

        return await SendRequest<TicketPurchaseResponseDto>(request);
    }

    private static string BuildBaseAddress(ApiOptions options)
    {
        var baseUrl = options.GatewayBaseUrl.TrimEnd('/');
        return $"{baseUrl}/TicketService/";
    }
}
