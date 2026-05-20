using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Shared.RabbitMq;

public sealed class RabbitMqConnectionProvider : IRabbitMqConnectionProvider
{
    private readonly IConnection _connection;

    public RabbitMqConnectionProvider(IOptions<RabbitMqOptions> options)
    {
        _connection = CreateConnection(options.Value);
    }

    public IConnection Connection => _connection;

    private static IConnection CreateConnection(RabbitMqOptions options)
    {
        var factory = new ConnectionFactory
        {
            HostName = options.Host,
            Port = options.Port,
            UserName = options.UserName,
            Password = options.Password
        };

        IConnection? connection = null;
        for (var i = 0; i < options.ConnectionRetryCount; i++)
        {
            try
            {
                connection = factory.CreateConnectionAsync().Result;
                break;
            }
            catch
            {
                Console.WriteLine($"RabbitMQ not ready, retrying ({i + 1}/{options.ConnectionRetryCount})...");
                Thread.Sleep(options.ConnectionRetryDelayMs);
            }
        }

        if (connection == null)
            throw new Exception($"Could not connect to RabbitMQ after {options.ConnectionRetryCount} attempts.");

        return connection;
    }

    public void Dispose()
    {
        _connection.CloseAsync().Wait();
        _connection.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        await _connection.CloseAsync();
        await _connection.DisposeAsync();
    }
}
