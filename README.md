# Video Processing (.NET 8 + RabbitMQ + Docker)

Mikroservis tabanlı video yükleme ve arka planda işleme sistemi.

## Mimari
- **API (`video-api`):** .NET 8 Web API; `POST /api/Videos/upload` ile dosyayı kaydeder ve `video-processing-queue` kuyruğuna mesaj bırakır.
- **Worker (`video-worker`):** .NET 8 BackgroundService; kuyruktaki mesajları tüketir ve paylaşılan volume üzerinden videoyu işler.
- **RabbitMQ (`video-rabbitmq`):** `rabbitmq:3-management` imajı; `service_healthy` healthcheck ile bağımlı servislerin hazır olmasını sağlar.
- **Ortak Volume (`uploaded_videos`):** `/app/UploadedVideos` dizini `api` ve `worker` arasında dosya kalıcılığı için paylaşılır.

## Hızlı Başlangıç
~~~bash
docker compose up --build -d
docker compose ps
docker compose down
~~~

- **Swagger UI:** `http://localhost:8080/swagger`
- **RabbitMQ UI:** `http://localhost:15672` (`guest` / `guest`)

## Ortam Değişkenleri
- `RabbitMQ__HostName` (`rabbitmq`)
- `RabbitMQ__QueueName` (`video-processing-queue`)
- `ASPNETCORE_ENVIRONMENT` (`Development`)

## Test ve CI/CD
~~~bash
dotnet test
~~~
GitHub Actions her push ve PR'da build ve test adımlarını otomatik çalıştırır.
