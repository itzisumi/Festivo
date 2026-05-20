
namespace AccessControlService.Database.Entities;

public partial class ScanLog
{
    public Guid Id { get; set; }  

    public string TicketCode { get; set; } = null!;

    public string GateId { get; set; } = null!;

    public string ScanType { get; set; } = null!;

    public string Result { get; set; } = null!;

    public string Reason { get; set; } = null!;

    public DateTime ScannedAt { get; set; }
}
