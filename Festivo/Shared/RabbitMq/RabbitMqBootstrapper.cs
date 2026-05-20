using Shared;

namespace Shared.RabbitMq;

public static class RabbitMqBootstrapper
{
    private static async Task EnsureQueueExists(
        Func<RabbitMqBuilder> builderFactory,
        string queueName,
        bool durable,
        IDictionary<string, object?>? args = null)
    {
        using var builder = builderFactory();
        builder.SetQueueName(queueName);
        await builder.CreateQueueDeclare(
            duarble: durable,
            QueueDelacreArguments: args
        );
    }

    public static async Task InitializeAsync(RabbitMqOptions options, IRabbitMqConnectionProvider provider)
    {
        if (!Enum.TryParse<RabbitMqBuilder.EExchangeType>(
                options.ExchangeType,
                true,
                out var exchangeType))
            throw new ArgumentException("Invalid ExchangeType");

        Func<RabbitMqBuilder> builderFactory = () =>
            new RabbitMqBuilder(
                provider.Connection,
                options.Exchange,
                options.Queue,
                options.RoutingKey
            );

        // Exchange (idempotent)
        using (var builder = builderFactory())
        {
            await builder.CreateExchangeDeclare(exchangeType, durable: true);
        }

        using (var builder = builderFactory())
        {
            builder.SetExchangeName(options.DeadLetterExchange);
            await builder.CreateExchangeDeclare(
                RabbitMqBuilder.EExchangeType.Topic,
                durable: true
            );
        }
        
        // DLQ
        await EnsureQueueExists(
            builderFactory,
            options.DeadLetterQueue,
            durable: true
        );

        using (var builder = builderFactory())
        {
            builder.SetExchangeName(options.DeadLetterExchange);
            builder.SetQueueName(options.DeadLetterQueue);
            builder.SetRoutingKey(options.DeadLetterRoutingKey);
            await builder.CreateQueueBinding();
        }


        // Primary Queue
        var queueArgs = new Dictionary<string, object?>
        {
            ["x-dead-letter-exchange"] = options.DeadLetterExchange,
            ["x-dead-letter-routing-key"] = options.DeadLetterRoutingKey
        };


        await EnsureQueueExists(
            builderFactory,
            options.Queue,
            durable: true,
            args: queueArgs
        );

        using (var builder = builderFactory())
        {
            builder.SetQueueName(options.Queue);
            builder.SetRoutingKey(options.RoutingKey);
            await builder.CreateQueueBinding();
        }
    }



}
