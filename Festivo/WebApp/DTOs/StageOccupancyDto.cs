namespace WebApp.DTOs;

public class StageOccupancyDto
{
    public string StageId { get; set; } = string.Empty;
    public int Current { get; set; }
    public int Capacity { get; set; }
}
