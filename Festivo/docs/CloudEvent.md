# Festivo – Event-Verträge (MS3) - geupdated (passend zu allen MS bis MS10)

## Serialisierung
Alle Events werden als **strukturierte CloudEvents** im **JSON-Format** serialisiert.  
Jede über RabbitMQ versendete Nachricht enthält das **vollständige CloudEvent-Envelope** inklusive Metadaten und Payload.

Die Erzeugung erfolgt zentral über `CloudEventFactory` (`Shared/Messaging/CloudEventFactory.cs`).
Wichtige Felder dabei:
- **Type**: Event-Typ (siehe `Shared/Messaging/EventTypes.cs`)
- **Source**: `urn:festivo:{service}`
- **Subject**: Korrelation (z. B. TicketId, TicketCode, SagaId, StageId)
- **Time**: UTC-Zeitstempel

## Versionierungsstrategie
Die Version eines Events ist Bestandteil des Event-Typs (z. B. `v1`, `v2`).  
Breaking Changes erfordern immer eine neue Version des Event-Typs.  
Consumer können mehrere Versionen eines Events parallel unterstützen.

---

## festivo.ticket.purchased.v1
**Producer:** TicketService (via Outbox + Background Worker)  
**Consumer:** AccessControlService, OrchestratorService, NotificationService

### Datenstruktur
- **ticketId (guid)**
- **ticketCode (string)**
- **purchasedAt (timestamp)**

---

## festivo.ticket.refunded.v1
**Producer:** TicketService (Refund-Flow)  
**Consumer:** AccessControlService, OrchestratorService, NotificationService

### Datenstruktur
- **ticketId (guid)**
- **ticketCode (string)**
- **refundedAt (timestamp)**
- **reason (string)**

---

## festivo.gate.entry.requested.v1
**Producer:** AccessControlService  
**Consumer:** NotificationService

### Datenstruktur (aktuell gesendet)
- **ticketCode (string)**
- **gateId (string)**
- **requestedAt (timestamp)**

---

## festivo.entry.granted.v1
**Producer:** AccessControlService  
**Consumer:** CrowdMonitorService, OrchestratorService, NotificationService

### Datenstruktur (aktuell gesendet)
- **ticketCode (string)**
- **gateId (string)**
- **grantedAt (timestamp)**

---

## festivo.entry.denied.v1
**Producer:** AccessControlService  
**Consumer:** OrchestratorService, NotificationService

### Datenstruktur (aktuell gesendet)
- **ticketCode (string)**
- **gateId (string)**
- **reason (string)**
- **deniedAt (timestamp)**

---

## festivo.gate.exit.granted.v1
**Producer:** AccessControlService  
**Consumer:** CrowdMonitorService, NotificationService

### Datenstruktur (aktuell gesendet)
- **ticketCode (string)**
- **gateId (string)**
- **grantedAt (timestamp)**

---

## festivo.gate.exit.denied.v1
**Producer:** AccessControlService  
**Consumer:** NotificationService

### Datenstruktur (aktuell gesendet)
- **ticketCode (string)**
- **gateId (string)**
- **reason (string)**
- **deniedAt (timestamp)**

---

## festivo.occupancy.updated.v1
**Producer:** CrowdMonitorService  
**Consumer:** NotificationService

### Datenstruktur
- **stageId (string)**
- **currentOccupancy (int)**
- **capacity (int)**
- **timestamp (timestamp)**

---

## Saga-Events (OrchestratorService)
Die Saga-Events werden vom OrchestratorService publiziert und vom NotificationService angezeigt.

### festivo.saga.started.v1
- **sagaId (guid)**
- **ticketId (guid)**
- **ticketCode (string)**
- **startedAt (timestamp)**

### festivo.saga.step.completed.v1
- **sagaId (guid)**
- **ticketId (guid)**
- **step (string)**
- **outcome (string)**
- **at (timestamp)**

### festivo.saga.compensated.v1
- **sagaId (guid)**
- **ticketId (guid)**
- **compensation (string)**
- **reason (string)**
- **at (timestamp)**

### festivo.saga.completed.v1
- **sagaId (guid)**
- **ticketId (guid)**
- **result (string)**
- **completedAt (timestamp)**

### festivo.saga.failed.v1
- **sagaId (guid)**
- **ticketId (guid)**
- **error (string)**
- **failedAt (timestamp)**

---

## Event-Typ-Mapping
Jedes CloudEvent enthält einen eindeutigen Event-Typ (z. B. `festivo.ticket.purchased.v1`).
Consumer werten diesen Typ explizit aus und ordnen ihn einer Contract-Klasse zu.
Die Deserialisierung der Payload erfolgt über `CloudEventJson.GetData<T>(...)`.

**Hinweis:**
Die Gate-Events (Entry/Exit) werden aktuell im `AccessControlService/Controllers/GateController.cs`
mit anonymen Objekten erstellt. Deshalb sind die Feldnamen dort (`ticketCode`, `grantedAt`, `deniedAt`)
und nicht zwingend identisch mit den Record-Typen in `Shared/Contracts/Events`.

---

## Test & Verifikation (Postman)
Beispiele zum Auslösen von Events:
- **TicketService:** `POST /tickets/purchase` (Event kommt über Outbox-Worker)
- **AccessControlService:** `POST /gates/scan-entry` und `POST /gates/scan-exit`

Die Events können danach in den Logs der Consumer oder über RabbitMQ nachvollzogen werden.

## Event-Diagram
> ![Diagram](images/cloudeventsdiagram.png)
