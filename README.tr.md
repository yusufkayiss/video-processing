# VideoProcessing - Asenkron Video İşleme Prototipi (`.NET 8` & `RabbitMQ`)

**Dil:** [English](README.md) | Türkçe

[![.NET 8 CI](https://github.com/yusufkayiss/video-processing/actions/workflows/dotnet.yml/badge.svg?branch=main)](https://github.com/yusufkayiss/video-processing/actions/workflows/dotnet.yml)
![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)
![C#](https://img.shields.io/badge/C%23-12-239120?logo=csharp)
![RabbitMQ](https://img.shields.io/badge/RabbitMQ-Message%20Broker-FF6600?logo=rabbitmq)
![Worker Service](https://img.shields.io/badge/.NET-Worker%20Service-512BD4?logo=dotnet)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker)

**.NET 8**, **RabbitMQ**, **Worker Service** ve **Docker Compose** ile geliştirilmiş; bir Web API'den gelen işleri asenkron olarak arka plana devreden olay güdümlü (event-driven) prototip. **Worker içindeki video işleme süreci şu an simüle edilmektedir.**

## Genel Bakış

`VideoProcessing`, dosya yükleme katmanını (`VideoProcessing.API`) arka plan işleme katmanından (`VideoProcessing.Worker`) **RabbitMQ** ile ayırır. API, yüklenen dosyaları paylaşılan Docker volume'üne (`/app/UploadedVideos`) kaydeder, kuyruğa bir iş mesajı bırakır ve işlemin bitmesini beklemeden `200 OK` döner. Gerçek transcoding henüz bağlı değildir; worker şu an ilerlemeyi simüle eder.

## İlgili Repolar

| Bileşen | Repo | Rol | Teknoloji & Durum |
| :--- | :--- | :---: | :--- |
| **Asenkron Video Platformu** | [`video-processing`](https://github.com/yusufkayiss/video-processing) | API & Worker | `.NET 8`, `RabbitMQ`, `Worker Service`, `Docker Compose`<br>Yükleme API'si + kuyruk + arka plan worker prototipi (işleme simüle edilir). |
| **Video Dönüştürücü** | [`video-codec`](https://github.com/yusufkayiss/video-codec) | Masaüstü Uygulaması (WinForms) | `.NET 8`, `WinForms`, `FFmpeg`<br>FFmpeg üzerine kurulu bağımsız Windows arayüzü; birim test kapsamı sınırlıdır. |

## Mimari & Olay Akışı

```mermaid
graph TD
    Client["İstemci / Swagger"] -->|"1. POST /api/Videos/upload"| API[".NET 8 Web API"]
    API -->|"2. Ham Dosyayı Kaydet"| Volume[("Ortak Volume<br>/app/UploadedVideos")]
    API -->|"3. Mesaj Yayınla"| MQ["RabbitMQ Broker"]
    API -->|"4. 200 OK"| Client
    MQ -->|"5. İşi Tüket"| Worker[".NET 8 Worker Service"]
    Worker -->|"6. Oku & İşlemeyi Simüle Et"| Volume

    style API fill:#161b22,stroke:#30363d,color:#e6edf3
    style MQ fill:#1e1b4b,stroke:#8b5cf6,color:#fff
    style Worker fill:#143322,stroke:#22c55e,color:#fff
    style Volume fill:#161b22,stroke:#30363d,color:#e6edf3
```

## Nasıl Çalışır?

1. İstemci, `POST /api/Videos/upload` endpoint'ine bir dosya gönderir (Swagger veya HTTP istemcisi ile).
2. `VideoProcessing.API`, dosyayı ortak `uploaded_videos` volume'üne (`/app/UploadedVideos`) kaydeder ve `video-processing-queue` kuyruğuna mesaj bırakır.
3. API beklemeden `200 OK` yanıtı döner.
4. `VideoProcessing.Worker`, RabbitMQ'dan mesajı tüketir ve video işleme ilerlemesini simüle eder (`%10... %50... %100`).

## Orkestrasyon & Yapılandırma

- **Sağlık Kontrolü & Başlatma Sırası:** `api` ve `worker` servisleri `rabbitmq` için `rabbitmq-diagnostics ping` (`service_healthy`) kontrolünün geçmesini bekler ve `restart: unless-stopped` politikasıyla çalışır.
- **Ortak Kalıcı Depolama:** `uploaded_videos` named volume'ü hem `api` hem `worker` konteynerlerinde `/app/UploadedVideos` yoluna bağlanır.
- **Ortam Değişkenleri:**
  - `RabbitMQ__HostName` (varsayılan: `rabbitmq`)
  - `RabbitMQ__QueueName` (varsayılan: `video-processing-queue`)
  - `ASPNETCORE_ENVIRONMENT` (varsayılan: `Development`)

## Mevcut Kısıtlar & Planlanan Geliştirmeler

- Worker tarafındaki video işleme simüle edilmektedir (henüz gerçek FFmpeg çalıştırılmıyor).
- Yükleme endpoint'i şu an `202 Accepted` yerine `200 OK` döner; dosya boyutu ve uzantı doğrulaması yoktur.
- Planlananlar: `202 Accepted` dönüşü, gerçek FFmpeg transcoding entegrasyonu, worker için RabbitMQ bağlantı retry/backoff mekanizması, güvenli dosya doğrulaması ve `.NET 10` yükseltmesi.

## Başlangıç

### Gereksinimler
- Kurulu ve çalışan **Docker Desktop**.

### Docker Compose ile Çalıştırma
```bash
git clone [https://github.com/yusufkayiss/video-processing.git](https://github.com/yusufkayiss/video-processing.git)
cd video-processing
docker compose up --build -d
docker compose ps
```

Worker loglarını izleme:
```bash
docker compose logs -f worker
```

Servisleri durdurma:
```bash
docker compose down
```

### Servis Adresleri
- **Web API Swagger:** `http://localhost:8080/swagger`
- **RabbitMQ Yönetim Paneli:** `http://localhost:15672` (`guest` / `guest`)

### Test & CI
```bash
dotnet test
```
GitHub Actions, her push ve pull request işleminde projeyi otomatik olarak derler ve birim testlerini çalıştırır.
