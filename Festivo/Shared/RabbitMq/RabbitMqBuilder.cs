using RabbitMQ.Client;

namespace Shared.RabbitMq;

public class RabbitMqBuilder:IDisposable, IAsyncDisposable
{
    private readonly bool _ownsConnection;
    public enum EExchangeType
    {
        Direct,
        Fanout,
        Headers,
        Topic
    }
    public RabbitMqBuilder(IConnection connection, string exchangeName, string queueName, string routingKey)
    {
        _ownsConnection = false;
        this.exchangeName = exchangeName;
        this.queueName = queueName;
        this.routingKey = routingKey;
        conn = connection;
        channel = conn.CreateChannelAsync().Result;
    }

    public RabbitMqBuilder(
        string host,
        int port,
        string exchangeName,
        string queueName,
        string routingKey,
        string userName,
        string password,
        int retryCount,
        int retryDelayMs)
    {
        _ownsConnection = true;
        this.exchangeName = exchangeName;
        this.queueName = queueName;
        this.routingKey = routingKey;
        conn = MakeConnection(host, port, userName, password, retryCount, retryDelayMs);
        channel = conn.CreateChannelAsync().Result;
    }

    public string exchangeName { get; private set; }
    public string queueName { get; private set; }
    public string routingKey { get; private set; }
    private IConnection conn;
    private IChannel channel;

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
        ConnectionFactory factory= new ConnectionFactory()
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

    public async Task CreateExchangeDeclare(EExchangeType type,
        bool durable=false,
        bool autoDelete=false,
        IDictionary<string,object?>? ExchangeDeclareArguments=null,
        bool noWait=false,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        await channel.ExchangeDeclareAsync(exchangeName, 
            type.ToString().ToLower(),
            durable,
            autoDelete,
            ExchangeDeclareArguments,
            noWait,
            cancellationToken);
    }
    
    public async Task<QueueDeclareOk> CreateQueueDeclare(
        bool duarble=false,
        bool exclusive=false, 
        bool autoDelete=false,
        IDictionary<string,object?>? QueueDelacreArguments=null,
        bool passive=false,
        bool noWait=false,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        return await channel.QueueDeclareAsync(queueName, 
            duarble, 
            exclusive, 
            autoDelete,
            QueueDelacreArguments,
            passive,
            noWait,
            cancellationToken);
    }

    public async Task CreateQueueBinding(
        IDictionary<string,object?>? QueueBindArguments=null,
        bool noWait=false,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        await channel.QueueBindAsync(
            queueName, 
            exchangeName, 
            routingKey,
            QueueBindArguments,
            noWait,
            cancellationToken);
    }
    
    public async Task CreateExchangeBinding(
        IDictionary<string,object?>? ExchangeBindArguments=null,
        bool noWait=false,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        await channel.ExchangeBindAsync(
            queueName, 
            exchangeName, 
            routingKey,
            ExchangeBindArguments,
            noWait,
            cancellationToken);
    }

    public async Task DeleteQueueBinding(
        IDictionary<string,object?>? ExchangeBindArguments=null,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        await channel.QueueUnbindAsync(
            queueName, 
            exchangeName, 
            routingKey,
            ExchangeBindArguments,
            cancellationToken);
    }
    
    public async Task DeleteExchangeBinding(
        IDictionary<string,object?>? ExchangeBindArguments=null,
        bool noWait=false,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        await channel.ExchangeUnbindAsync(
            queueName, 
            exchangeName, 
            routingKey,
            ExchangeBindArguments,
            noWait,
            cancellationToken);
    }
    
    public async Task DeleteExchange(
        bool ifUnused=false,
        bool noWait=false,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        await channel.ExchangeDeleteAsync(
            exchangeName, 
            ifUnused,
            noWait,
            cancellationToken);
    }
    
    public async Task<uint> DeleteQueue(
        bool ifUnused=false,
        bool ifEmpty=false,
        bool noWait=false,
        CancellationToken cancellationToken = default(CancellationToken))
    {
        return await channel.QueueDeleteAsync(
            queueName,
            ifUnused,
            ifEmpty,
            noWait,
            cancellationToken);
    }
    
    /// <summary>
    /// Clears all messages out of the queue
    /// </summary>
    public async Task<uint> PurgeQueue(
        CancellationToken cancellationToken = default(CancellationToken))
    {
        return await channel.QueuePurgeAsync(
            queueName,
            cancellationToken);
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
