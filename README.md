# VideoProcessing - Asynchronous Video Processing Prototype (`.NET 8` & `RabbitMQ`)

**Language:** English | [Türkçe](README.tr.md)

[![.NET 8 CI](https://github.com/yusufkayiss/video-processing/actions/workflows/dotnet.yml/badge.svg?branch=main)](https://github.com/yusufkayiss/video-processing/actions/workflows/dotnet.yml)
![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)
![C#](https://img.shields.io/badge/C%23-12-239120?logo=csharp)
![RabbitMQ](https://img.shields.io/badge/RabbitMQ-Message%20Broker-FF6600?logo=rabbitmq)
![Worker Service](https://img.shields.io/badge/.NET-Worker%20Service-512BD4?logo=dotnet)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker)

Event-driven prototype built with **.NET 8**, **RabbitMQ**, a **Worker Service**, and **Docker Compose** demonstrating asynchronous job offloading from a Web API. **Video processing inside the worker is currently simulated.**

## Overview

`VideoProcessing` separates file upload ingestion (`VideoProcessing.API`) from background execution (`VideoProcessing.Worker`) using **RabbitMQ**. The API stores uploaded files in a shared Docker volume (`/app/UploadedVideos`), publishes a job message, and returns `200 OK` without waiting for processing to finish. Actual transcoding is not wired up yet; the worker currently simulates processing progress.

## Related Repositories

| Component | Repository | Role | Stack & Status |
| :--- | :--- | :---: | :--- |
| **Async Video Platform** | [`video-processing`](https://github.com/yusufkayiss/video-processing) | API & Worker | `.NET 8`, `RabbitMQ`, `Worker Service`, `Docker Compose`<br>Upload API + queue + background worker prototype (processing currently simulated). |
| **Video Converter** | [`video-codec`](https://github.com/yusufkayiss/video-codec) | Desktop App (WinForms) | `.NET 8`, `WinForms`, `FFmpeg`<br>Standalone Windows GUI wrapper around FFmpeg; unit test coverage is currently minimal. |

## Architecture & Event Flow

```mermaid
graph TD
    Client["Client / Swagger"] -->|"1. POST /api/Videos/upload"| API[".NET 8 Web API"]
    API -->|"2. Save Raw File"| Volume[("Shared Volume<br>/app/UploadedVideos")]
    API -->|"3. Publish Message"| MQ["RabbitMQ Broker"]
    API -->|"4. 200 OK"| Client
    MQ -->|"5. Consume Job"| Worker[".NET 8 Worker Service"]
    Worker -->|"6. Read & Simulate Processing"| Volume

    style API fill:#161b22,stroke:#30363d,color:#e6edf3
    style MQ fill:#1e1b4b,stroke:#8b5cf6,color:#fff
    style Worker fill:#143322,stroke:#22c55e,color:#fff
    style Volume fill:#161b22,stroke:#30363d,color:#e6edf3
```

## How It Works

1. The client sends a file to `POST /api/Videos/upload` (via Swagger or HTTP client).
2. `VideoProcessing.API` saves the file to the shared `uploaded_videos` volume (`/app/UploadedVideos`) and publishes a message to `video-processing-queue`.
3. The API returns `200 OK` immediately.
4. `VideoProcessing.Worker` consumes the message from RabbitMQ and simulates processing progress (`10%... 50%... 100%`).

## Orchestration & Configuration

- **Health Checks & Startup Order:** `api` and `worker` wait for `rabbitmq` to pass `rabbitmq-diagnostics ping` (`service_healthy`) and use `restart: unless-stopped`.
- **Shared Persistence:** Named volume `uploaded_videos` is mounted to `/app/UploadedVideos` on both `api` and `worker`.
- **Environment Variables:**
  - `RabbitMQ__HostName` (default: `rabbitmq`)
  - `RabbitMQ__QueueName` (default: `video-processing-queue`)
  - `ASPNETCORE_ENVIRONMENT` (default: `Development`)

## Current Limitations & Planned Improvements

- Worker video processing is simulated (no FFmpeg execution yet).
- Upload endpoint currently returns `200 OK` instead of `202 Accepted` and lacks upload size/extension validation.
- Planned: return `202 Accepted`, add real FFmpeg transcoding, worker RabbitMQ connection retry/backoff, secure file handling, and upgrade to `.NET 10`.

## Getting Started

### Prerequisites
- **Docker Desktop** installed and running.

### Run via Docker Compose
```bash
git clone [https://github.com/yusufkayiss/video-processing.git](https://github.com/yusufkayiss/video-processing.git)
cd video-processing
docker compose up --build -d
docker compose ps
```

Monitor worker logs:
```bash
docker compose logs -f worker
```

Stop services:
```bash
docker compose down
```

### Service Endpoints
- **Web API Swagger:** `http://localhost:8080/swagger`
- **RabbitMQ Management Dashboard:** `http://localhost:15672` (`guest` / `guest`)

### Testing & CI
```bash
dotnet test
```
GitHub Actions automatically builds the solution and runs unit tests on every push and pull request.
