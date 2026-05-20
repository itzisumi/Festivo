using Shared.Contracts.Events;
using Shared.Messaging;
using TicketService.Database.Repositories;
using TicketService.Messaging;

namespace TicketService.Services;

public class TicketServiceBackground:BackgroundService
{
    private readonly OutboxRepository _outboxRepo;
    private readonly EventPublisher _publisher;

    private int wait = 1;

    public TicketServiceBackground(OutboxRepository outboxRepo, EventPublisher publisher)
    {
        _outboxRepo = outboxRepo;
        _publisher = publisher;
    }
    
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var tickets=(await _outboxRepo.FindAsync(x => x.Sent == false)).ToList();
            foreach (var ticket in tickets)
            {
                if (!await Send(ticket.TicketId, ticket.Ticket.TicketCode))
                {
                    if(wait<60)
                        wait++;
                    continue;
                }
                wait = 1;
                    
                ticket.Sent = true;
                await _outboxRepo.UpdateAsync(ticket);
            }
            await _outboxRepo.SaveChangesAsync();
            await Task.Delay(1000*wait, stoppingToken);
        }
    }

    private async Task<bool> Send(Guid ticketId,string ticketCode)
    {
        var evt = new TicketPurchasedV1(
            ticketId,
            ticketCode,
            DateTimeOffset.UtcNow
        );

        var cloudEvent = CloudEventFactory.Create(
            EventTypes.TicketPurchasedV1,
            "ticket-service",
            ticketId.ToString(),
            evt
        );

        try
        {
            await _publisher.PublishAsync(cloudEvent);
            return true;
        }
        catch (Exception e)
        {
            Console.WriteLine($"[TicketServiceBackground] Publish failed for TicketId={ticketId}: {e.Message}");
            return false;
        }
    }
}
