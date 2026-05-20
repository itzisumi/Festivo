# MS7 – Netzwerkkommunikation (SignalR)

## Entscheidung

Für MS7 verbindet sich das Frontend **direkt** mit dem NotificationService
über SignalR.
```http
http://localhost:5004/hubs/notifications
```
Das API Gateway (YARP) wird für SignalR **nicht verwendet**.

---

## Begründung

Diese Lösung wurde aus folgenden Gründen gewählt:

- SignalR verwendet **WebSockets**, die über ein API Gateway zusätzliche Konfiguration erfordern.
- Das bestehende YARP-Gateway ist hauptsächlich für **HTTP-REST-Aufrufe** gedacht.
- Eine direkte Verbindung ist **einfacher umzusetzen** und zuverlässiger.
- Der NotificationService dient nur zur **Anzeige von Events** und enthält keine komplexe Logik.
- Transparenz und Echtzeitdarstellung sind wichtiger als komplexe Routing-Logik.

---

## Architektische Einordnung

- Der NotificationService fungiert als **Echtzeit-Event-Server**.
- Das Frontend empfängt die Events passiv und zeigt sie im Live-Status an.
- Das API Gateway bleibt für klassische Backend-APIs zuständig.
- Die Systemarchitektur bleibt übersichtlich und leicht verständlich.