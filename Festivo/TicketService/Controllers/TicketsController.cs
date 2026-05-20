using CloudNative.CloudEvents;
using Microsoft.AspNetCore.Mvc;
using Shared.Contracts.Events;
using Shared.Messaging;
using Shared.Utils;
using TicketService.Messaging;

namespace TicketService.Endpoints;

[ApiController]
[Route("tickets")]
public class TicketsController : ControllerBase
{
    private readonly TicketService.Services.TicketService _ticketService;
    private readonly EventPublisher _eventPublisher;

    public TicketsController(TicketService.Services.TicketService ticketService,
        EventPublisher eventPublisher)
    {
        _ticketService = ticketService;
        _eventPublisher = eventPublisher;
    }
    [HttpPost("purchase")]
    public async Task<IActionResult> Purchase()
    {
        var (ticketId, ticketCode) = await _ticketService.PurchaseAsync();

        return Ok(new
        {
            TicketId = ticketId,
            TicketCode = ticketCode
        });
    }

    [HttpPost("refund")]
    public async Task<IActionResult> Refund([FromBody] RefundRequest request)
    {
        if (request.TicketId == Guid.Empty && string.IsNullOrWhiteSpace(request.TicketCode))
        {
            return BadRequest(new { Result = "Denied", Reason = "TicketId or TicketCode required" });
        }

        var reason = string.IsNullOrWhiteSpace(request.Reason)
            ? "System refund"
            : request.Reason;

        var (success, ticketId, ticketCode) =
            await _ticketService.RefundAsync(request.TicketId, request.TicketCode, reason);

        if (!success)
            return NotFound(new { Result = "NotFound" });

        return Ok(new
        {
            Result = "Refunded",
            TicketId = ticketId,
            TicketCode = ticketCode
        });
    }

    /*[HttpPost("purchase")]
    public async Task<IActionResult> Purchase()
    {
        var (ticketId, ticketCode) = await _ticketService.PurchaseAsync();
        
        var cloudEvent = new CloudEvent
        {
            Id = Guid.NewGuid().ToString(),
            Source = new Uri("festivo://ticket-service"),
            Type = EventTypes.TicketPurchasedV1,
            Time = DateTimeOffset.UtcNow,
            DataContentType = "application/json",
            Data = new TicketPurchasedV1(
                ticketId,
                ticketCode,
                DateTimeOffset.UtcNow
            )
        };
        
        await _eventPublisher.PublishAsync(cloudEvent);

        return Ok(new
        {
            TicketId = ticketId,
            TicketCode = ticketCode
        });
    }*/

    public record RefundRequest(Guid TicketId, string TicketCode, string Reason);
}
