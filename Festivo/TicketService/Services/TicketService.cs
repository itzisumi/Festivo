using Shared.Contracts.Events;
using Shared.Messaging;
using Shared.Utils;
using TicketService.Database.Entities;
using TicketService.Database.Repositories;
using TicketService.Messaging;
using TicketDb = TicketService.Database.Entities.Ticket;

namespace TicketService.Services;

public class TicketService
{
    private readonly TicketRepository _repo;
    private readonly OutboxRepository _outboxRepo;
    private readonly EventPublisher _publisher;

    public TicketService(TicketRepository repo,OutboxRepository outboxRepo, EventPublisher publisher)
    {
        _repo = repo;
        _outboxRepo = outboxRepo;
        _publisher = publisher;
    }

    public async Task<(Guid TicketId, string TicketCode)> PurchaseAsync()
    {
        var ticketId = Guid.NewGuid();
        //var ticketCode = TicketCodeGenerator.Generate("FESTIVO") + "-999";
        var ticketCode = TicketCodeGenerator.Generate("FESTIVO");
        var dbTicket = new TicketDb
        {
            TicketId = ticketId,
            TicketCode = ticketCode,
            Status = "Purchased",
            PurchasedAt = DateTime.UtcNow
        };
        
        var dbOutBox = new OutboxTicket()
        {
            Sent = false,
            TicketId = ticketId
        };

        await _repo.AddAsync(dbTicket);
        await _outboxRepo.AddAsync(dbOutBox);
        await _repo.SaveChangesAsync();

        return (ticketId, ticketCode);
    }

    public async Task<(bool Success, Guid TicketId, string TicketCode)> RefundAsync(
        Guid ticketId,
        string? ticketCode,
        string reason)
    {
        TicketDb? ticket = null;

        if (ticketId != Guid.Empty)
        {
            ticket = (await _repo.FindAsync(t => t.TicketId == ticketId))
                .FirstOrDefault();
        }

        if (ticket == null && !string.IsNullOrWhiteSpace(ticketCode))
        {
            ticket = (await _repo.FindAsync(t => t.TicketCode == ticketCode))
                .FirstOrDefault();
        }

        if (ticket == null)
            return (false, Guid.Empty, "");

        if (!string.Equals(ticket.Status, "Refunded", StringComparison.OrdinalIgnoreCase))
        {
            ticket.Status = "Refunded";
            ticket.OutboxTicket!.Sent = false;
            await _repo.UpdateAsync(ticket);
            if(ticket.OutboxTicket!=null)
                await _outboxRepo.UpdateAsync(ticket.OutboxTicket);
            await _repo.SaveChangesAsync();
        }

        return (true, ticket.TicketId, ticket.TicketCode);
    }
}
