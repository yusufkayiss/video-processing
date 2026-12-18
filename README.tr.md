# VideoProcessing - Asenkron Video İşleme Prototipi (`.NET 8` & `RabbitMQ`)

**Dil:** [English](README.md) | Türkçe

[![.NET 8 CI](https://github.com/yusufkayiss/video-processing/actions/workflows/dotnet.yml/badge.svg?branch=main)](https://github.com/yusufkayiss/video-processing/actions/workflows/dotnet.yml)
![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)
![C#](https://img.shields.io/badge/C%23-12-239120?logo=csharp)
![RabbitMQ](https://img.shields.io/badge/RabbitMQ-Message%20Broker-FF6600?logo=rabbitmq)
![Worker Service](https://img.shields.io/badge/.NET-Worker%20Service-512BD4?logo=dotnet)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker)

**.NET 8**, **RabbitMQ**, **Worker Service** ve **Docker Compose** ile asenkron iş devretme akışını gösteren olay güdümlü prototip. **Worker içindeki video işleme şu an simüle edilmektedir.**

## Genel Bakış

`VideoProcessing`, dosya yükleme katmanını (`VideoProcessing.API`) arka plan yürütmesinden (`VideoProcessing.Worker`) **RabbitMQ** ile ayırır. API yüklenen dosyayı lokal diske kaydeder, kuyruğa mesaj bırakır ve işleme bitmesini beklemeden `200 OK` döner. Gerçek transcoding henüz bağlı değildir; worker şu an işlem ilerlemesini simüle eder.

## İlgili Depolar

| Bileşen | GitHub Deposu | Rol | Teknoloji Yığını & Durum |
| :--- | :--- | :---: | :--- |
| **Async Video Platform** | [`video-processing`](https://github.com/yusufkayiss/video-processing) | API & Worker | `.NET 8`, `RabbitMQ`, `Worker Service`, `Docker Compose`<br>Upload API + kuyruk + worker prototipi (video işleme şu an simüle edilmektedir). |
| **Video Dönüştürücü** | [`video-codec`](https://github.com/yusufkayiss/video-codec) | Masaüstü Uygulama (WinForms) | `.NET 8`, `WinForms`, `FFmpeg`<br>FFmpeg için bağımsız Windows masaüstü arayüzü; birim test kapsamı şu an temel düzeydedir. |

## Mimari & Olay Akışı

```mermaid
graph TD
    Client["İstemci / Swagger"] -->|"1. POST /api/videos/upload"| API[".NET 8 Web API"]
    API -->|"2. Ham Dosyayı Kaydet"| Disk[("Lokal Disk")]
    API -->|"3. Mesaj Yayınla"| MQ["RabbitMQ Broker"]
    API -->|"4. 200 OK"| Client
    MQ -->|"5. İşi Tüket"| Worker[".NET 8 Worker Service"]
    Worker -->|"6. İşlemeyi Simüle Et"| Disk

    style API fill:#161b22,stroke:#30363d,color:#e6edf3
    style MQ fill:#1e1b4b,stroke:#8b5cf6,color:#fff
    style Worker fill:#143322,stroke:#22c55e,color:#fff
    style Disk fill:#161b22,stroke:#30363d,color:#e6edf3
```

## Nasıl Çalışır?

1. İstemci `POST /api/videos/upload` uç noktasına (Swagger veya HTTP istemcisi ile) dosya gönderir.
2. `VideoProcessing.API` dosyayı lokal diskteki `UploadedVideos` klasörüne kaydeder ve `video-processing-queue` kuyruğuna mesaj yayınlar.
3. API doğrudan `200 OK` yanıtı döner.
4. `VideoProcessing.Worker` kuyruktaki mesajı tüketir ve işleme ilerlemesini simüle eder (`%10... %50... %100`).

## Mevcut Kısıtlar ve Planlanan İyileştirmeler

- Worker içindeki video işleme simüle edilmektedir (henüz gerçek FFmpeg çalıştırmaz).
- Upload uç noktası şu an `202 Accepted` yerine `200 OK` döner ve dosya boyutu/uzantı doğrulaması yoktur.
- Planlanan: `202 Accepted` dönüşü, gerçek FFmpeg transcoding entegrasyonu, güvenli dosya/ortak volume yönetimi ve `.NET 10` geçişi.

## Kurulum ve Çalıştırma

### Ön Koşullar
- Bilgisayarda **Docker Desktop** kurulu ve çalışır durumda olmalıdır.

### Docker Compose ile Çalıştırma
```bash
git clone https://github.com/yusufkayiss/video-processing.git
cd video-processing
docker compose up --build -d
```

Worker loglarını izlemek için:
```bash
docker compose logs -f
```

### Servis Adresleri
- **Web API Swagger Arayüzü:** `http://localhost:8080/swagger`
- **RabbitMQ Yönetim Paneli:** `http://localhost:15672` (`guest` / `guest`)
