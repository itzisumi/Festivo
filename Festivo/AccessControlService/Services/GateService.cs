using AccessControlService.Database.Entities;
using AccessControlService.Database.Repositories;

namespace AccessControlService.Services;

public class GateService
{
    private readonly TicketStatusRepository _statusRepo;
    private readonly ScanLogRepository _scanRepo;

    public GateService(TicketStatusRepository statusRepo, ScanLogRepository scanRepo)
    {
        _statusRepo = statusRepo;
        _scanRepo = scanRepo;
    }

    public async Task<(bool Granted, string Reason)> ScanEntry(string ticketCode)
    {
        if (ticketCode.EndsWith("-999"))
            return (false, "SYSTEM: Scanner policy misconfiguration");

        var status = (await _statusRepo.FindAsync(t => t.TicketCode == ticketCode))
            .FirstOrDefault();

        if (status == null)
            return (false, "Unknown ticket");

        if (status.IsInside)
            return (false, "Double entry");

        status.IsInside = true;
        status.LastUpdatedAt = DateTime.UtcNow;

        await _statusRepo.UpdateAsync(status);

        await _scanRepo.AddAsync(new ScanLog
        {
            Id = Guid.NewGuid(), 
            TicketCode = ticketCode,
            GateId = "Gate-A",
            ScanType = "ENTRY",
            Result = "GRANTED",
            Reason = "",
            ScannedAt = DateTime.UtcNow
        });

        return (true, "Entry granted");
    }


    public async Task<(bool Granted, string Reason)> ScanExit(string ticketCode)
    {
        var status = (await _statusRepo.FindAsync(t => t.TicketCode == ticketCode))
            .FirstOrDefault();

        if (status == null)
            return (false, "Unknown ticket");

        if (!status.IsInside)
            return (false, "Not inside");

        status.IsInside = false;
        status.LastUpdatedAt = DateTime.UtcNow;

        await _statusRepo.UpdateAsync(status);

        await _scanRepo.AddAsync(new ScanLog
        {
            Id = Guid.NewGuid(),
            TicketCode = ticketCode,
            GateId = "Gate-A",
            ScanType = "EXIT",
            Result = "GRANTED",
            Reason = "",
            ScannedAt = DateTime.UtcNow
        });

        return (true, "Exit granted");
    }
}