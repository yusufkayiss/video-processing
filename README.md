# VideoProcessing - Asynchronous Video Processing Architecture (`.NET 8` & `RabbitMQ`)

[![.NET 8 CI](https://github.com/yusufkayiss/video-processing/actions/workflows/dotnet.yml/badge.svg?branch=main)](https://github.com/yusufkayiss/video-processing/actions/workflows/dotnet.yml)
![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)
![C#](https://img.shields.io/badge/C%23-12-239120?logo=csharp)
![RabbitMQ](https://img.shields.io/badge/RabbitMQ-Message%20Broker-FF6600?logo=rabbitmq)
![Worker Service](https://img.shields.io/badge/.NET-Worker%20Service-512BD4?logo=dotnet)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker)

Asynchronous, event-driven backend architecture built with **.NET 8**, **RabbitMQ**, **Worker Services**, and **Docker** for non-blocking video processing.

---

## English

### Overview

`VideoProcessing` is an event-driven backend system developed to offload heavy, CPU-intensive tasks (such as video transcoding and compression) from the primary REST API (`VideoProcessing.API`) to background consumers (`VideoProcessing.Worker`), ensuring maximum responsiveness and zero thread blocking.

### Video Processing Ecosystem

| Component | Repository | Role | Stack & Responsibility |
| :--- | :--- | :---: | :--- |
| **Async Video Platform** | [`video-processing`](https://github.com/yusufkayiss/video-processing) | Producer & Worker | `.NET 8`, `RabbitMQ`, `Worker Service`, `Docker Compose`<br>REST API ingestion, message queue orchestration & background worker execution. |
| **Core Codec Engine** | [`video-codec`](https://github.com/yusufkayiss/video-codec) | Core Library | `.NET 8`, `C#`, `FFmpeg`, `xUnit`, `SOLID`<br>Decoupled transcoding engine, media info parsing & multi-threaded FFmpeg execution. |

### Architecture & Event Flow

```mermaid
graph TD
    Client["Client / Swagger"] -->|"1. POST /upload"| API[".NET 8 Web API"]
    API -->|"2. Save Raw File"| Disk[("Local Disk")]
    API -->|"3. Publish Event"| MQ["RabbitMQ Broker"]
    API -->|"4. 202 Accepted"| Client
    MQ -->|"5. Consume Task"| Worker[".NET 8 Worker Service"]
    Worker -->|"6. Process Video"| Disk

    style API fill:#161b22,stroke:#30363d,color:#e6edf3
    style MQ fill:#1e1b4b,stroke:#8b5cf6,color:#fff
    style Worker fill:#143322,stroke:#22c55e,color:#fff
    style Disk fill:#161b22,stroke:#30363d,color:#e6edf3
```

### Tech Stack & Components

- **`.NET 8` (`VideoProcessing.API`):** Serves as the **Producer** layer that receives video upload requests, persists raw payloads, and dispatches task events to RabbitMQ.
- **`.NET 8` (`VideoProcessing.Worker`):** Operates as the **Consumer** layer, running in the background to listen to queues and execute asynchronous video processing workflows.
- **RabbitMQ:** Message broker driving decoupled communication, persistence, and queue management between the Web API and Worker instances.
- **Docker & Docker Compose:** Multi-container packaging (`Dockerfile` per service) and `docker-compose.yml` orchestration for single-command local deployment.

### How It Works

1. The client uploads a video payload via the Web API (**Swagger**).
2. The API saves the raw file to disk and publishes a message containing the file metadata/path to `video-processing-queue`.
3. The API immediately returns a `202 Accepted` response to the client, eliminating HTTP request timeouts or thread blocking.
4. The background **Worker Service** picks up the queued message and performs asynchronous video processing (`10%... 50%... 100%`).

### Key Engineering Benefits

- **High Performance:** Heavy encoding and transformation workloads are offloaded from the HTTP pipeline, keeping the primary API fast and responsive.
- **Horizontal Scalability:** Under high traffic, additional **Worker** instances can be scaled independently to distribute processing loads without modifying the Web API.
- **Message Durability:** If the worker service restarts or goes offline, incoming jobs remain safely persisted in RabbitMQ until consumption resumes.

### Getting Started

#### Prerequisites
- **Docker Desktop** installed and running.

#### Run Full Stack via Docker Compose (Recommended)
```bash
git clone https://github.com/yusufkayiss/video-processing.git
cd video-processing
docker compose up --build -d
```

Monitor background worker logs:
```bash
docker compose logs -f
```

#### Service Endpoints
- **Web API Swagger:** `http://localhost:8080/swagger`
- **RabbitMQ Management Dashboard:** `http://localhost:15672` (`guest` / `guest`)

---

## Türkçe

### Genel Bakış

`VideoProcessing`, web uygulamalarında video işleme ve sıkıştırma gibi yüksek işlemci yükü gerektiren ağır operasyonların ana API katmanını (`VideoProcessing.API`) kilitlemesini önlemek amacıyla **Olay Güdümlü Mimari (Event-Driven Architecture)** kullanılarak geliştirilmiş asenkron backend sistemidir.

### Video İşleme Ekosistemi

| Bileşen | GitHub Deposu | Rol | Teknoloji Yığını & Sorumluluk |
| :--- | :--- | :---: | :--- |
| **Async Video Platform** | [`video-processing`](https://github.com/yusufkayiss/video-processing) | API & Worker | `.NET 8`, `RabbitMQ`, `Worker Service`, `Docker Compose`<br>REST API üzerinden video kabulü, kuyruk orkestrasyonu ve arka plan işleyici servisi. |
| **Core Codec Engine** | [`video-codec`](https://github.com/yusufkayiss/video-codec) | Çekirdek Kütüphane | `.NET 8`, `C#`, `FFmpeg`, `xUnit`, `SOLID`<br>Bağımsız transcoding motoru, medya metadata ayrıştırma ve çok izlekli FFmpeg yürütme. |

### Mimari & Olay Akışı

```mermaid
graph TD
    Client["İstemci / Swagger"] -->|"1. POST /upload"| API[".NET 8 Web API"]
    API -->|"2. Ham Dosyayı Kaydet"| Disk[("Lokal Disk")]
    API -->|"3. Mesaj Yayınla"| MQ["RabbitMQ Broker"]
    API -->|"4. 202 Sıraya Alındı"| Client
    MQ -->|"5. Görevi Tüket"| Worker[".NET 8 Worker Service"]
    Worker -->|"6. Videoyu İşle"| Disk

    style API fill:#161b22,stroke:#30363d,color:#e6edf3
    style MQ fill:#1e1b4b,stroke:#8b5cf6,color:#fff
    style Worker fill:#143322,stroke:#22c55e,color:#fff
    style Disk fill:#161b22,stroke:#30363d,color:#e6edf3
```

### Teknolojiler & Bileşenler

- **`.NET 8` (`VideoProcessing.API`):** Video yükleme isteklerini karşılayan, ham dosyayı kaydeden ve kuyruğa olay mesajı gönderen **Producer (Üretici)** katmanı.
- **`.NET 8` (`VideoProcessing.Worker`):** Arka planda kuyruğu dinleyen ve asenkron video işleme adımlarını yürüten **Consumer (Tüketici)** servisi.
- **RabbitMQ:** Web API ile Worker servisleri arasındaki asenkron iletişimi ve mesaj kalıcılığını sağlayan mesaj kuyruğu sistemi.
- **Docker & Docker Compose:** Her servis için ayrı `Dockerfile` ve `docker-compose.yml` ile tek komutla ayağa kalkabilen konteyner mimarisi.

### Nasıl Çalışır?

1. Kullanıcı Web API (**Swagger**) üzerinden bir video yükleme isteği gönderir.
2. API ham videoyu diske kaydeder ve dosya yolunu `video-processing-queue` kuyruğuna mesaj olarak yayınlar.
3. API kullanıcıya anında `202 Accepted` (Sıraya Alındı) yanıtı döner; istemci uzun süren işleme sürecini beklemek zorunda kalmaz.
4. Arka planda çalışan **Worker Service**, kuyruktaki mesajı tüketerek asenkron işleme adımını yürütür (`%10... %50... %100`).

### Projenin Sağladığı Avantajlar

- **Yüksek Performans:** Ağır video dönüştürme yükleri HTTP katmanından ayrıştırıldığı için ana Web API sürekli hızlı ve yanıt verebilir kalır.
- **Yatay Ölçeklenebilirlik (Scalability):** Yük arttığında API koduna dokunmadan arka plandaki **Worker** örnekleri bağımsız olarak çoğaltılabilir.
- **Mesaj Dayanıklılığı (Durability):** Worker servisi kapalı olsa veya yeniden başlasa bile gelen işler RabbitMQ kuyruğunda güvenle saklanır ve servis açıldığında işlenmeye devam eder.

### Kurulum ve Çalıştırma

#### Ön Koşullar
- Bilgisayarınızda **Docker Desktop** kurulu ve çalışır durumda olmalıdır.

#### Docker Compose ile Tüm Sistemi Çalıştırma (Önerilen)
```bash
git clone https://github.com/yusufkayiss/video-processing.git
cd video-processing
docker compose up --build -d
```

Arka plan servis loglarını canlı izlemek için:
```bash
docker compose logs -f
```

#### Servis Adresleri
- **Web API Swagger Arayüzü:** `http://localhost:8080/swagger`
- **RabbitMQ Yönetim Paneli:** `http://localhost:15672` (`guest` / `guest`)
