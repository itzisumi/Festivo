using AccessControlService.DTOs;
using AccessControlService.Services;
using AccessControlService.Messaging;
using Microsoft.AspNetCore.Mvc;
using Shared.Contracts.Events;
using Shared.Messaging;

namespace AccessControlService.Controllers;

[ApiController]
[Route("gates")]
public class GatesController : ControllerBase
{
    private readonly GateService _gateService;
    private readonly AccessEventSender _sender;

    public GatesController(GateService gateService, AccessEventSender sender)
    {
        _gateService = gateService;
        _sender = sender;
    }

    [HttpPost("scan-entry")]
    public async Task<IActionResult> ScanEntry([FromBody] ScanRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.TicketCode))
            return BadRequest(new { Result = "Denied", Reason = "TicketCode missing" });

        var gateId = "Gate-A";

        var requested = CloudEventFactory.Create(
            EventTypes.EntryRequestedV1,
            sourceService: "accesscontrol",
            subject: request.TicketCode,
            data: new
            {
                TicketCode = request.TicketCode,
                GateId = gateId,
                RequestedAt = DateTimeOffset.UtcNow
            }
        );

        await _sender.PublishAsync(requested);

        var (granted, reason) = await _gateService.ScanEntry(request.TicketCode);

        if (granted)
        {
            var grantedEvt = CloudEventFactory.Create(
                EventTypes.EntryGrantedV1,
                "accesscontrol",
                request.TicketCode,
                new
                {
                    TicketCode = request.TicketCode,
                    GateId = gateId,
                    GrantedAt = DateTimeOffset.UtcNow
                }
            );

            await _sender.PublishAsync(grantedEvt);
        }
        else
        {
            var deniedEvt = CloudEventFactory.Create(
                EventTypes.EntryDeniedV1,
                "accesscontrol",
                request.TicketCode,
                new
                {
                    TicketCode = request.TicketCode,
                    GateId = gateId,
                    Reason = reason,
                    DeniedAt = DateTimeOffset.UtcNow
                }
            );

            await _sender.PublishAsync(deniedEvt);
        }

        return Ok(new
        {
            Result = granted ? "Granted" : "Denied",
            Reason = reason,
            Timestamp = DateTimeOffset.UtcNow
        });
    }

    [HttpPost("scan-exit")]
    public async Task<IActionResult> ScanExit([FromBody] ScanRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.TicketCode))
            return BadRequest(new { Result = "Denied", Reason = "TicketCode missing" });

        var gateId = "Gate-A";

        var (granted, reason) = await _gateService.ScanExit(request.TicketCode);

        if (granted)
        {
            var grantedEvt = CloudEventFactory.Create(
                EventTypes.ExitGrantedV1,
                "accesscontrol",
                request.TicketCode,
                new
                {
                    TicketCode = request.TicketCode,
                    GateId = gateId,
                    GrantedAt = DateTimeOffset.UtcNow
                }
            );

            await _sender.PublishAsync(grantedEvt);
        }
        else
        {
            var deniedEvt = CloudEventFactory.Create(
                EventTypes.ExitDeniedV1,
                "accesscontrol",
                request.TicketCode,
                new
                {
                    TicketCode = request.TicketCode,
                    GateId = gateId,
                    Reason = reason,
                    DeniedAt = DateTimeOffset.UtcNow
                }
            );

            await _sender.PublishAsync(deniedEvt);
        }

        return Ok(new
        {
            Result = granted ? "Granted" : "Denied",
            Reason = reason,
            Timestamp = DateTimeOffset.UtcNow
        });
    }
}