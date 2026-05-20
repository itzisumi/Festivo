namespace Shared.Utils;


public static class TicketCodeGenerator
{
    private static int _counter = 0;
    private static readonly object _lock = new();

    public static string Generate(string prefix = "TICKET")
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");

        int count;
        lock (_lock)
        {
            _counter = (_counter + 1) % 1000; // 000–999
            count = _counter;
        }

        return $"{prefix}-{timestamp}-{count:D3}";
    }
}