# MS8 – Migration

## Ziel
Für MS8 sollen **TicketService** und **AccessControlService** ihre Daten **in einer Datenbank** speichern.  
Kein In-Memory-State mehr.

---

## Daten-Ownership
- **TicketService**: Tabelle `Tickets`
- **AccessControlService**: Tabellen `TicketStatus`, `ScanLog`
- Jeder Service hat **seine eigene DB / sein eigenes Schema**
- **Keine gemeinsamen Tabellen**

---

## Schema-Grundsätze
- Kleine, einfache Tabellen
- Nur notwendige Felder (z.B `ticketId`, `ticketCode`, `isInside`)
- IDs als **GUID** (`char(36)`)
- Status als einfache Werte (String / Boolean)

---

#### 1) Initiale Migration erstellen (pro Service separat)
Im jeweiligen Service-Projekt ausführen:

**TicketService**
```bash
dotnet ef migrations add MS8_Initial --project TicketService --startup-project TicketService
dotnet ef database update --project TicketService --startup-project TicketService
```
**AccessControlService**
```bash
dotnet ef migrations add MS8_Initial --project AccessControlService --startup-project AccessControlService
dotnet ef database update --project AccessControlService --startup-project AccessControlService
```

#### 2) Änderung am Schema
Wenn sich ein Feld ändert (z. B. int -> Guid):
```bash
dotnet ef migrations add MS8_AdjustIds --project <Service> --startup-project <Service>
dotnet ef database update --project <Service> --startup-project <Service>
```

#### 3) Reset-Strategie (nur Entwicklung)

Falls in der Entwicklung schnell wieder ein **leerer Ausgangszustand** benötigt wird, gibt es zwei einfache Möglichkeiten.

**Option A:**
- Datenbank bzw. Schema manuell löschen  
  (z. B. `DROP DATABASE ...`)
- Danach die Migration erneut ausführen:
  ```bash
  dotnet ef database update

**Option B:**
```bash
dotnet ef database drop --force --project <Service> --startup-project <Service>
dotnet ef database update --project <Service> --startup-project <Service>
```