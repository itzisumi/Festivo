# Festivo

A distributed festival management platform built with .NET 9 microservices, RabbitMQ and Blazor WebAssembly.

---

## Screenshots

<table>
  <tr>
    <td><img src="assets/PurchaseTicket.png" alt="Purchase Ticket" /></td>
    <td><img src="assets/EntryTicket.png" alt="Scan Entry" /></td>
  </tr>
  <tr>
    <td align="center">Ticket purchase</td>
    <td align="center">Scan entry / exit</td>
  </tr>
  <tr>
    <td><img src="assets/LiveStatus.png" alt="Live Status" /></td>
    <td><img src="assets/dockerContainer.png" alt="Docker containers" /></td>
  </tr>
  <tr>
    <td align="center">Live status feed</td>
    <td align="center">All 11 containers running</td>
  </tr>
</table>

---

## What it does

Festivo simulates a real festival operation end to end. Attendees buy tickets through the web frontend, staff scan them at the gate to grant or deny entry, and the live status page shows a real-time event feed as things happen across the system.

Everything communicates through an event-driven pipeline. When a ticket is scanned, the AccessControlService publishes a CloudEvent to RabbitMQ. The OrchestratorService picks it up, coordinates the response, and the CrowdMonitorService updates the live headcount. The NotificationService pushes the activity to the frontend over SignalR.

---

## Architecture

```
Browser (Blazor WASM)
        │
        ▼
  ApiGateway (YARP, HTTPS :5001)
        │
        ├── TicketService       — ticket creation and lookup
        ├── AccessControlService — entry / exit scanning
        ├── OrchestratorService  — saga coordinator
        ├── ScheduleService      — event scheduling
        ├── CrowdMonitorService  — headcount tracking
        ├── NotificationService  — SignalR push to frontend
        └── CallbackService      — async callback handling
                │
           RabbitMQ (CloudEvents)
                │
             MySQL 8
```

---

## Tech stack

**Backend** — ASP.NET Core 9, C#, YARP (API Gateway), CloudEvents, RabbitMQ.Client

**Frontend** — Blazor WebAssembly, SignalR

**Messaging** — RabbitMQ 3 with CloudEvents standard

**Database** — MySQL 8.1, one schema per service

**Infrastructure** — Docker, docker-compose, nginx

---

## How to run

Docker and Docker Compose are the only requirements.

Clone the repo and navigate into the project folder:

```bash
git clone https://github.com/itzisumi/Festivo.git
cd Festivo/Festivo
```

Generate the TLS certificate for the API Gateway on first run:

```powershell
dotnet dev-certs https --clean
dotnet dev-certs https -ep .\docker\https\festivo-gateway.pfx -p "festivo"
dotnet dev-certs https --trust
```

Then start everything:

```bash
docker compose up --build
```

| Service | URL |
|---------|-----|
| Web App | http://localhost:5008 |
| API Gateway (HTTPS) | https://localhost:5001 |
| RabbitMQ UI | http://localhost:15672 |

RabbitMQ credentials: `festivo / festivo`

To stop and wipe the database:

```bash
docker compose down -v
```

---

## Project structure

```
festivo-distributed-system/
├── Festivo/
│   ├── ApiGateway/
│   ├── AccessControlService/
│   ├── CallbackService/
│   ├── CrowdMonitorService/
│   ├── NotificationService/
│   ├── OrchestratorService/
│   ├── ScheduleService/
│   ├── TicketService/
│   ├── WebApp/             Blazor WASM frontend
│   └── Shared/             DTOs and shared models
├── docker/
│   └── https/              TLS certificate (generated locally)
└── docker-compose.yml
```
