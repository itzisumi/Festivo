
# Transactional Outbox Pattern (MS9)

## Ziel
Wenn ein Service etwas in die DB schreibt und danach abstürzt, sollen die
Events trotzdem nicht verloren gehen.

---

## Datenbank-Teil (Outbox)
Die Outbox ist eine eigene Tabelle `OutboxTicket` mit:
- `TicketId` (Primary Key, 1:1 zum Ticket)
- `Sent` (bool, ob das Event schon gesendet wurde)

Die Outbox speichert nicht das Event selbst, sondern nur den Bezug zum Ticket.
Der Background-Worker holt sich dann die Ticketdaten und baut daraus das Event.

---

## Ablauf beim Kauf (Purchase)
1) Ticket wird erstellt
2) Outbox-Eintrag wird erstellt (`Sent = false`)
3) Ein einziges `SaveChanges()` speichert beides in derselben DB-Transaktion

---

## Ablauf beim Refund
Beim Refund wird der Ticketstatus auf `Refunded` gesetzt und der Outbox-Eintrag
wieder auf `Sent = false` gesetzt. Damit wird der Background-Worker getriggert.

---

## Background Publisher
Der `TicketServiceBackground` läuft dauerhaft:
- Er sucht alle Outbox-Einträge mit `Sent = false`
- Er baut ein `TicketPurchasedV1` Event und published es
- Wenn das Publish klappt: `Sent = true` und speichern
- Wenn es fehlschlaegt: Eintrag bleibt auf `false` und wird später neu versucht

---

## Doppelte Nachrichten (Duplikate)
Normalfall: Ein Event wird nur einmal gesendet, weil `Sent = true` gesetzt wird.

Aber: Wenn der Service direkt nach dem Publish abstürzt, bevor `Sent = true`
gespeichert wird, kann das Event später nochmal kommen. Deshalb müssen
Consumer idempotent sein (siehe `docs/Idempotency.md`).

---

## Was passiert, wenn RabbitMQ down ist?
Im Background-Worker gibt es einen einfachen Retry mit Wartezeit:
- Beim Fehler wird `wait` um 1 erhöht
- Maximum ist 60 (also 60 Sekunden warten)
- Danach wird wieder versucht
- Bei Erfolg wird `wait` wieder auf 1 gesetzt

Das heißt: Die Wartezeit steigt langsam an, aber höchstens bis eine Minute.
