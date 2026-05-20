# RabbitMQ – Messaging Setup (MS2)

## Ziel
Dieses Dokument beschreibt die RabbitMQ‑Integration im Projekt **Festivo** gemäß den MS2‑Anforderungen. Ziel ist eine konsistente, nachvollziehbare und fehlertolerante asynchrone Kommunikation zwischen den Backend‑Services.

---

## Architekturentscheidung

**Entscheidung:**
- **Ein zentraler Topic‑Exchange** für alle Services
- **Service‑spezifische Queues**
- **Service‑spezifische Dead‑Letter‑Queues (DLQ)**
- **Gemeinsamer Dead‑Letter‑Exchange (DLX)**

**Begründung:**
- Klare Trennung der Verantwortlichkeiten
- Fehler eindeutig einem Service zuordenbar
- Geringer Konfigurations‑ und Wartungsaufwand
- Best Practice für Microservice‑Architekturen

---

## Namenskonvention

| Element | Schema | Beispiel |
|------|-------|---------|
| Exchange | `festivo.events` | `festivo.events` |
| Exchange-Typ | konfigurierbar (Standard: `topic`) | `topic` |
| Routing Key | `{service}.*` | `ticket.*` |
| Queue | `{service}.queue` | `accesscontrol.queue` |
| Dead‑Letter‑Queue | `{service}.queue.dlq` | `accesscontrol.queue.dlq` |

**Hinweis zum Exchange-Typ:**  
Der Exchange-Typ ist über die Konfiguration (`ExchangeType`) steuerbar.
Im Projekt wird standardmäßig ein `topic`-Exchange verwendet, da dieser
eine flexible und servicebasierte Zustellung über Routing Keys ermöglicht.
Andere Typen (z. B. `direct`, `fanout`) könnten bei Bedarf ohne Codeänderung
konfiguriert werden.

---

## appsettings.json

Jeder Backend‑Service besitzt eine eigene RabbitMQ‑Konfiguration.

```json
{
  "RabbitMq": {
    "Host": "localhost",
    "Port": 5672,
    "Exchange": "festivo.events",
    "Queue": "accesscontrol.queue",
    "RoutingKey": "ticket.*",
    "ExchangeType": "Topic"
  }
}
```

**Hinweise:**
- Die Konfiguration ist identisch aufgebaut in allen Services
- Nur `Queue`, `RoutingKey` und `ExchangeType` sind service‑spezifisch

## Service-Übersicht (RabbitMQ-Konfiguration)

Die folgende Tabelle zeigt die RabbitMQ-Konfiguration aller Backend-Services.
Alle Services verwenden den zentralen Topic-Exchange `festivo.events`.
Unterschiede bestehen ausschließlich in Queue-Name und Routing-Key.

| Service | Exchange | Queue | RoutingKey                    | ExchangeType |
|--------|----------|-------|-------------------------------|--------------|
| TicketService | `festivo.events` | `ticket.queue` | `festivo.ticket.purchased.v1` | `Topic` |
| AccessControlService | `festivo.events` | `accesscontrol.queue` | `festivo.#`                    | `Topic` |
| CallbackService | `festivo.events` | `callback.queue` | `callback.*`                  | `Topic` |
| CrowdMonitorService | `festivo.events` | `crowdmonitor.queue` | `#*`                          | `Topic` |
| NotificationService | `festivo.events` | `notification.queue` | `#*`                          | `Topic` |
| OrchestratorService | `festivo.events` | `orchestrator.queue` | `orchestrator.*`              | `Topic` |
| ScheduleService | `festivo.events` | `schedule.queue` | `schedule.*`                  | `Topic` |

**Hinweis:**  
Der Exchange-Typ ist technisch konfigurierbar, projektweit wird jedoch
ein `Topic`-Exchange verwendet, um eine flexible, eventbasierte Kommunikation
zwischen den Services zu ermöglichen.


---

## Initialisierung der Infrastruktur

Die notwendige RabbitMQ‑Infrastruktur wird **automatisch beim Service‑Start** erstellt.

### Ablauf beim Start eines Services
1. Exchange wird deklariert
2. Queue wird deklariert
3. Binding (Exchange -> Queue) wird erstellt
DLQ‑Infrastruktur wird analog erstellt

### Program.cs (Auszug)

```csharp
using (var scope = app.Services.CreateScope())
{
    var options = scope.ServiceProvider
        .GetRequiredService<IOptions<RabbitMqOptions>>()
        .Value;

    await RabbitMqBootstrapper.InitializeAsync(options);
}
```

**Eigenschaft:**
- Idempotent (mehrfaches Starten ist unkritisch)
- Keine manuelle Einrichtung im RabbitMQ‑UI notwendig

---

## Nachrichten versenden (Producer)

Ein dedizierter **Test‑Endpoint** erlaubt das gezielte Senden einer Test‑Message.

### Test‑Endpoint

```http
POST /publish-event
```

### Verhalten
- Erzeugt ein Test‑Event (`TicketPurchasedV1`)
- Serialisiert es als CloudEvent
- Published es auf `festivo.events`

### Beispiel‑Log
```
Event sent: TicketPurchasedV1 with TicketId <GUID>
```

---

## Nachrichten empfangen (Consumer)

Jeder Service besitzt einen Consumer, der:
- Nachrichten konsumiert
- Den Empfang **sichtbar loggt**
- Fehler explizit behandelt

### Erfolgreiche Verarbeitung
```csharp
return true; // ACK
```

### Fehlerhafte Verarbeitung
```csharp
return false; // NACK -> Dead‑Letter‑Queue
```

### Sichtbarkeit
- Jeder Empfang wird geloggt
- Jeder Fehler wird geloggt

---

## Error Handling & Zuverlässigkeit

### Anforderungen & Umsetzung

| Anforderung | Umsetzung |
|------------|----------|
| Fehler sichtbar | Logging im Consumer |
| Keine Silent Loss | ACK nur bei Erfolg |
| Fehlgeschlagene Messages | NACK (requeue:false) |
| Nachrichtenverlust | durch ACK/NACK-Mechanismus und DLQ verhindert |
| Kein Consumer aktiv | Message bleibt in der Queue (Ready) |

### Message‑Zustände

| Situation | Ergebnis |
|---------|----------|
| Verarbeitung erfolgreich | ACK – Message erledigt |
| Verarbeitung fehlgeschlagen | NACK – Message in DLQ |
| Service‑Crash | Message wird erneut zugestellt |

---

## Dead‑Letter‑Queues (DLQ)

- Pro Main-Queue existiert **eine eigene Dead-Letter-Queue (DLQ)**
- Dead-Letter-Routing erfolgt über denselben Exchange (`festivo.events`)
- Eine Nachricht wird **nur dann** in die DLQ verschoben, wenn sie vom Consumer
  explizit per `NACK` mit `requeue=false` abgelehnt wird




