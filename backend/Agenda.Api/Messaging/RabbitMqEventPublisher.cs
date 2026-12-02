using RabbitMQ.Client;

namespace Agenda.Api.Messaging;

public sealed class RabbitMqEventPublisher(IConfiguration configuration, ILogger<RabbitMqEventPublisher> logger) : IEventPublisher, IDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private IConnection? connection;
    private IModel? channel;
    private bool disposed;
    private readonly string exchange = configuration["RabbitMq:Exchange"] ?? "agenda.events";
    private readonly string queue = configuration["RabbitMq:Queue"] ?? "agenda.events";

    public async Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            EnsureConnected();
            var body = System.Text.Encoding.UTF8.GetBytes(message.Payload);
            var properties = channel!.CreateBasicProperties();
            properties.MessageId = message.Id;
            properties.Type = message.EventType;
            properties.ContentType = "application/json";
            properties.DeliveryMode = 2;
            channel.BasicPublish(exchange, message.EventType, mandatory: true, basicProperties: properties, body: body);
            channel.WaitForConfirmsOrDie(TimeSpan.FromSeconds(5));
            logger.LogInformation("Published event {EventType} with id {EventId}", message.EventType, message.Id);
        }
        catch
        {
            ResetConnection();
            throw;
        }
        finally
        {
            gate.Release();
        }
    }

    private void EnsureConnected()
    {
        if (connection is { IsOpen: true } && channel is { IsOpen: true }) return;
        ResetConnection();
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMq:Host"] ?? "localhost",
            Port = int.TryParse(configuration["RabbitMq:Port"], out var port) ? port : AmqpTcpEndpoint.UseDefaultPort,
            UserName = configuration["RabbitMq:Username"] ?? "guest",
            Password = configuration["RabbitMq:Password"] ?? "guest",
            VirtualHost = configuration["RabbitMq:VirtualHost"] ?? "/",
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(10),
            RequestedHeartbeat = TimeSpan.FromSeconds(30)
        };
        connection = factory.CreateConnection("Agenda.Api");
        channel = connection.CreateModel();
        channel.ExchangeDeclare(exchange, ExchangeType.Topic, durable: true, autoDelete: false);
        channel.QueueDeclare(queue, durable: true, exclusive: false, autoDelete: false);
        channel.QueueBind(queue, exchange, "contacts.#");
        channel.ConfirmSelect();
    }

    private void ResetConnection()
    {
        try { channel?.Dispose(); } catch { }
        try { connection?.Dispose(); } catch { }
        channel = null;
        connection = null;
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        gate.Wait();
        try { ResetConnection(); }
        finally { gate.Release(); gate.Dispose(); }
    }

}
