using System.Text;
using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;

namespace VideoProcessing.API.Services
{
    public class QueueService : IQueueService
    {
        private readonly string _hostname;
        private readonly string _queueName;

        public QueueService(IConfiguration configuration)
        {
            _hostname = configuration["RabbitMQ:HostName"] ?? "localhost";
            _queueName = configuration["RabbitMQ:QueueName"] ?? "video-processing-queue";
        }

        public async Task SendToQueueAsync(string videoPath, CancellationToken cancellationToken = default)
        {
            var factory = new ConnectionFactory { HostName = _hostname };

            using var connection = await factory.CreateConnectionAsync(cancellationToken);
            using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

            await channel.QueueDeclareAsync(
                queue: _queueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: cancellationToken);

            var body = Encoding.UTF8.GetBytes(videoPath);
            var properties = new BasicProperties { Persistent = true };

            await channel.BasicPublishAsync(
                exchange: "",
                routingKey: _queueName,
                mandatory: false,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);
        }
    }
}