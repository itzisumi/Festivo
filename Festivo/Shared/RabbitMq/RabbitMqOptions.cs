namespace Shared.RabbitMq;

public class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string Host { get; init; } = "localhost";
    public int Port { get; init; } = 5672;
    public string UserName { get; init; } = "guest";
    public string Password { get; init; } = "guest";

    public string Exchange { get; init; } = string.Empty;
    public string Queue { get; init; } = string.Empty;
    public string RoutingKey { get; init; } = string.Empty;
    public string ExchangeType { get; init; } = "Topic";
    public string DeadLetterQueue => $"{Queue}.dlq";
    public string DeadLetterRoutingKey => $"{Queue}.dlq";
    public string DeadLetterExchange { get; set; } = "festivo.events.dlx";
    public int ConnectionRetryCount { get; init; } = 60;
    public int ConnectionRetryDelayMs { get; init; } = 1000;
}
