# MS11 - CallbackService

## REST Ablauf
1. `OrchestratorService` ruft `GET /api/enriched-info/{ticketCode}` beim `CallbackService` auf.
2. `CallbackService` ruft synchron den `ScheduleService` auf:
`GET /api/schedule/enriched-info/{ticketCode}`.
3. `ScheduleService` liefert Werte für `artistName` und `stageName`.

## Timeouts
- `OrchestratorService -> CallbackService`: `Services:CallbackServiceTimeoutSeconds` (Standard: `2s`)
- `CallbackService -> ScheduleService`: `Services:ScheduleServiceTimeoutSeconds` (Standard: `2s`)

## Fehlerbehandlung
- Wenn `ScheduleService` fehlschlägt oder ein Timeout hat, liefert `CallbackService` Fallback:
`Unknown Artist` / `Unknown Stage`.
- Wenn `CallbackService` fehlschlägt oder ein Timeout hat, speichert `OrchestratorService` ebenfalls Fallback-Werte.
- Bei späteren Saga-Schritten wird erneut angereichert, solange nur Fallback-Werte vorhanden sind.

## Caching (bestehende DB)
- Der minimale Cache nutzt die bestehende `OrchestratorServicedb`:
`EntrySagas.artistName` und `EntrySagas.stageName`
- Erfolgreiche Enrichment-Werte werden pro Ticket in der Saga gespeichert und wiederverwendet
