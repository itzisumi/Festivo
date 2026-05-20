# Festivo – Notes

## Zweck dieser Datei

Diese Datei enthält technische Notizen, Architekturentscheidungen und
offene Punkte zum Projekt. Sie dient als internes Dokument und ergänzt
die technischen Informationen im README.

## Projektübersicht & Ports
| Projekt | Port | Typ | Kurzbeschreibung |
|-------|------|-----|------------------|
| AccessControlService | 5010  | ASP.NET Core Web API | Zutrittskontrolle an Gates, Prüfung von Ticketcodes für Entry und Exit. |
| ApiGateway | 5001 | ASP.NET Core Web API (YARP) | Zentraler Einstiegspunkt für das Frontend, leitet Requests an die Backend-Services weiter. |
| CallbackService | 5002 | ASP.NET Core Web API | Synchrone Abfragen zwischen Services bei fehlendem Event-Kontext. |
| CrowdMonitorService | 5003 | ASP.NET Core Web API | Überwachung der Besucheranzahl und Erkennung von Kapazitätsgrenzen. |
| NotificationService | 5004 | ASP.NET Core Web API + SignalR | Versand von System- und Statusmeldungen sowie Echtzeit-Benachrichtigungen. |
| OrchestratorService | 5005 | ASP.NET Core Web API | Koordination von langlaufenden Geschäftsprozessen mittels Saga-Orchestrierung. |
| ScheduleService | 5006 | ASP.NET Core Web API | Verwaltung von Bühnen- und Zeitplänen (Artists, Stages, Zeitfenster). |
| TicketService | 5007 | ASP.NET Core Web API | Verwaltung von Tickets (Kauf, Status, Rückerstattung). |
| WebApp (Blazor WASM) | 5008 | Blazor WebAssembly | Frontend-Anwendung für Benutzerinteraktion im Browser. |
| Shared | –    | .NET Class Library | Gemeinsame Contracts und Helper ohne eigene Laufzeit. |