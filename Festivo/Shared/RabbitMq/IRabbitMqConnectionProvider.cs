using RabbitMQ.Client;

namespace Shared.RabbitMq;

public interface IRabbitMqConnectionProvider : IAsyncDisposable, IDisposable
{
    IConnection Connection { get; }
}
