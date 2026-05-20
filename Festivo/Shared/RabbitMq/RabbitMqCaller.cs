using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Shared.RabbitMq;

public class RabbitMqCaller<T> : IDisposable, IAsyncDisposable
{
    private readonly bool _ownsConnection;
    private static readonly CreateChannelOptions PublishConfirmChannelOptions = new(
        publisherConfirmationsEnabled: true,
        publisherConfirmationTrackingEnabled: true,
        outstandingPublisherConfirmationsRateLimiter: null,
        consumerDispatchConcurrency: null
    );

    public RabbitMqCaller(IRabbitMqConnectionProvider provider, RabbitMqOptions options)
        : this(provider.Connection, options.Exchange, options.Queue, options.RoutingKey)
    { }

    public RabbitMqCaller(IRabbitMqConnectionProvider provider, string exchangeName = "", string queueName = "", string routingKey = "")
        : this(provider.Connection, exchangeName, queueName, routingKey)
    { }

    public RabbitMqCaller(IConnection connection, string exchangeName = "", string queueName = "", string routingKey = "")
    {
        _ownsConnection = false;
        this.exchangeName = exchangeName;
        this.queueName = queueName;
        this.routingKey = routingKey;
        conn = connection;
        channel = conn.CreateChannelAsync(PublishConfirmChannelOptions).Result;
    }

    public RabbitMqCaller(RabbitMqOptions options)
        : this(
            options.Host,
            options.Port,
            options.Exchange,
            options.Queue,
            options.RoutingKey,
            options.UserName,
            options.Password,
            options.ConnectionRetryCount,
            options.ConnectionRetryDelayMs)
    { }

    public RabbitMqCaller(string host, int port, string queueName) : this(host, port, "", queueName, "")
    { }

    public RabbitMqCaller(string host, int port, string exchangeName, string routingKey) : this(host, port, exchangeName, "", routingKey)
    { }

    public RabbitMqCaller(
        string host,
        int port,
        string exchangeName = "",
        string queueName = "",
        string routingKey = "",
        string userName = "guest",
        string password = "guest",
        int retryCount = 10,
        int retryDelayMs = 1000)
    {
        _ownsConnection = true;
        this.exchangeName = exchangeName;
        this.queueName = queueName;
        this.routingKey = routingKey;
        conn = MakeConnection(host, port, userName, password, retryCount, retryDelayMs);
        channel = conn.CreateChannelAsync(PublishConfirmChannelOptions).Result;
    }

    public string exchangeName { get; private set; }
    public string queueName { get; private set; }
    public string routingKey { get; private set; }
    private IConnection conn;
    private IChannel channel;

    private Func<T, byte[]>? CustomSerialize = null;
    private Func<byte[], T?>? CustomDeserialize = null;

    public void SetCustomSerialize(Func<T, byte[]> fn) => CustomSerialize = fn;
    public void SetCustomDeserialize(Func<byte[], T?> fn) => CustomDeserialize = fn;

    public void SetExchangeName(string exchangeName) => this.exchangeName = exchangeName;
    public void SetQueueName(string queueName) => this.queueName = queueName;
    public void SetRoutingKey(string routingKey) => this.routingKey = routingKey;

    private IConnection MakeConnection(
        string host,
        int port,
        string userName,
        string password,
        int retryCount,
        int retryDelayMs)
    {
        ConnectionFactory factory = new ConnectionFactory()
        {
            HostName = host,
            Port = port,
            UserName = userName,
            Password = password
        };

        IConnection? connection = null;
        for (int i = 0; i < retryCount; i++)
        {
            try
            {
                connection = factory.CreateConnectionAsync().Result;
                break;
            }
            catch
            {
                Console.WriteLine($"RabbitMQ not ready, retrying ({i + 1}/{retryCount})...");
                Thread.Sleep(retryDelayMs);
            }
        }

        if (connection == null)
            throw new Exception($"Could not connect to RabbitMQ after {retryCount} attempts.");

        return connection;
    }

    private byte[] SerializeMsg(T Item)
    {
        string json = JsonSerializer.Serialize(Item);
        byte[] messageBodyBytes = System.Text.Encoding.UTF8.GetBytes(json);
        string base64 = Convert.ToBase64String(messageBodyBytes);
        return System.Text.Encoding.UTF8.GetBytes(base64);
    }

    private T? DeserializeMsg(byte[] bytes)
    {
        string base64 = System.Text.Encoding.UTF8.GetString(bytes);
        byte[] messageBodyBytes = System.Convert.FromBase64String(base64);
        string json = System.Text.Encoding.UTF8.GetString(messageBodyBytes);
        return JsonSerializer.Deserialize<T>(json);
    }

    public async Task SendMsg(T Item,
        bool mandatory = false,
        BasicProperties? properties = null,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        if (!conn.IsOpen || channel.IsClosed)
            throw new InvalidOperationException("RabbitMQ connection/channel is closed.");

        properties ??= new BasicProperties();

        byte[] messageBodyBytes;

        messageBodyBytes = CustomSerialize == null ?
            SerializeMsg(Item) : CustomSerialize(Item);

        await channel.BasicPublishAsync(exchangeName, routingKey, mandatory, properties, messageBodyBytes, cancellationToken);
    }

    public async Task<string> ActivatedReceiver(Func<T?, object, BasicDeliverEventArgs, bool> func)
    {
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (ch, ea) =>
        {
            try
            {
                var body = ea.Body.ToArray();

                T? result =
                    CustomDeserialize == null
                        ? DeserializeMsg(body)
                        : CustomDeserialize(body);

                Console.WriteLine(">>> MESSAGE RECEIVED");

                bool ack = func(result, ch, ea);

                if (ack)
                    await channel.BasicAckAsync(ea.DeliveryTag, false);
                else
                    await channel.BasicNackAsync(ea.DeliveryTag, false, false); // -> DLQ
            }
            catch (Exception ex)
            {
                Console.WriteLine("!!! CONSUMER ERROR");
                Console.WriteLine(ex);

                await channel.BasicNackAsync(ea.DeliveryTag, false, false);
            }
        };

        // this consumer tag identifies the subscription
        // when it has to be cancelled
        return await channel.BasicConsumeAsync(queueName, false, consumer);
    }

    public async Task DeactivatedReceiver(string consumerTag)
    {
        await channel.BasicCancelAsync(consumerTag);
    }

    private async Task Close()
    {
        await channel.CloseAsync();
        if (_ownsConnection)
        {
            await conn.CloseAsync();
        }
    }

    public void Dispose()
    {
        Close().Wait();
        channel.Dispose();
        if (_ownsConnection)
        {
            conn.Dispose();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await Close();
        await channel.DisposeAsync();
        if (_ownsConnection)
        {
            await conn.DisposeAsync();
        }
    }
}
