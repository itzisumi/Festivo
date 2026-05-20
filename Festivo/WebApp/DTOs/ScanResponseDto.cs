namespace WebApp.DTOs;

public class ScanResponseDto
{
    public string Result { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}