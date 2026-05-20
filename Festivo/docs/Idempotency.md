# Idempotenz von Consumern - geupdated (passend zu allen MS bis MS10)

## Anforderung
Consumers müssen für **mindestens ein Event idempotent** sein, damit eine mehrfache Zustellung derselben Nachricht keine falschen oder doppelten Zustände erzeugt.

---

## Gewähltes Event
**Event:** `festivo.ticket.purchased.v1`  
**Consumer:** `EntrySagaConsumer` (OrchestratorService) 

Dieses Event startet die Entry-Saga. Wenn es doppelt kommt, darf die Saga nicht erneut gestartet werden.

---

## Umsetzung der Idempotenz
Im Orchestrator werden bereits verarbeitete Event-IDs pro Saga gespeichert:

```csharp
private static bool TryMarkProcessed(EntrySagaState saga, string? eventId)
{
    if (string.IsNullOrWhiteSpace(eventId))
        return true;

    lock (saga.ProcessedEventIds)
    {
        return saga.ProcessedEventIds.Add(eventId);
    }
}
```

Vor jeder Verarbeitung wird `TryMarkProcessed(...)` aufgerufen.  
Wenn die ID schon vorhanden ist, wird das Event ignoriert.

Die IDs werden als JSON im Feld `ProcessedEventIds` der Saga-DB gespeichert
(`EntrySaga` / `DbSagaStore`). Dadurch bleibt die Idempotenz auch nach einem
Service-Restart erhalten.

---

## Warum das idempotent ist
- RabbitMQ liefert **at-least-once**, Events können mehrfach ankommen
- Jedes CloudEvent hat eine eindeutige `Id`
- Der Orchestrator speichert diese IDs dauerhaft pro Saga

---

## Zusatz (NotificationService)
Im NotificationService gibt es ein In-Memory-Dedupe:

```csharp
private static readonly HashSet<string> _seenEventIds = new();
```

Damit werden Duplikate während der Laufzeit ignoriert. Nach einem Neustart
ist der Speicher wieder leer.
