using System.Text;
using Microsoft.Extensions.Configuration;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace VideoProcessing.Worker
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly string _hostname;
        private readonly string _queueName;
        private IConnection? _connection;
        private IChannel? _channel;

        public Worker(ILogger<Worker> logger, IConfiguration configuration)
        {
            _logger = logger;
            _hostname = configuration["RabbitMQ:HostName"] ?? "localhost";
            _queueName = configuration["RabbitMQ:QueueName"] ?? "video-processing-queue";
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var factory = new ConnectionFactory { HostName = _hostname };

            _connection = await factory.CreateConnectionAsync(stoppingToken);
            _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

            await _channel.QueueDeclareAsync(
                queue: _queueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: null,
                cancellationToken: stoppingToken);

            // Aynı anda sadece 1 video işlensin
            await _channel.BasicQosAsync(
                prefetchSize: 0,
                prefetchCount: 1,
                global: false,
                cancellationToken: stoppingToken);

            _logger.LogInformation(" [*] Tavşan uykudan uyandı, video mesajlarını bekliyor... (Kuyruk: {QueueName})", _queueName);

            var consumer = new AsyncEventingBasicConsumer(_channel);

            consumer.ReceivedAsync += async (model, ea) =>
            {
                var body = ea.Body.ToArray();
                var videoPath = Encoding.UTF8.GetString(body);

                _logger.LogInformation(" [⬇️] Kuyruktan yeni bir video yolu yakalandı: {VideoPath}", videoPath);

                try
                {
                    _logger.LogInformation(" [🎬] Video işleme (sıkıştırma) işlemi arka planda başlatıldı...");

                    for (int i = 10; i <= 100; i += 10)
                    {
                        await Task.Delay(1000, stoppingToken);
                        _logger.LogInformation("       [🔄] Video İşleniyor: %{Progress}", i);
                    }

                    _logger.LogInformation(" [✅] Tebrikler! Video pürüzsüzce işlendi ve hazır hale getirildi.");

                    await _channel.BasicAckAsync(
                        deliveryTag: ea.DeliveryTag,
                        multiple: false,
                        cancellationToken: stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogWarning(" [⚠️] İşlem iptal edildi: {VideoPath}", videoPath);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, " [❌] Video işlenirken bir sorun çıktı: {VideoPath}", videoPath);

                    if (_channel is { IsOpen: true })
                    {
                        await _channel.BasicNackAsync(
                            deliveryTag: ea.DeliveryTag,
                            multiple: false,
                            requeue: false,
                            cancellationToken: stoppingToken);
                    }
                }
            };

            await _channel.BasicConsumeAsync(
                queue: _queueName,
                autoAck: false,
                consumer: consumer,
                cancellationToken: stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(1000, stoppingToken);
            }
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            if (_channel != null) await _channel.CloseAsync(cancellationToken);
            if (_connection != null) await _connection.CloseAsync(cancellationToken);
            await base.StopAsync(cancellationToken);
        }
    }
}