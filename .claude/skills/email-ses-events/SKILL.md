---
name: email-ses-events
description: Ingesta de eventos de Amazon SES (envío, entrega, rebote, queja, apertura, clic, rechazo, retraso) vía SNS → SQS → Wolverine, con correlación por MessageId, idempotencia y actualización de mensajes, eventos, estadísticas y supresiones. Úsala al implementar o modificar el procesamiento de eventos de entrega.
---

# Eventos de SES

## Cuándo usarla
- Al configurar la cola de eventos o su listener de Wolverine.
- Al mapear un tipo de evento de SES a cambios en el dominio.
- Al depurar estados de `EmailMessage` o estadísticas incorrectas.

## Reglas
1. Ruta en producción: Configuration Set de SES → tópico SNS → cola SQS → listener Wolverine (`WolverineFx.AmazonSqs`) en el Worker. En desarrollo no hay SES: el listener usa la cola de PostgreSQL y los eventos se simulan en tests.
2. El mensaje SQS trae el envelope de SNS. Valida que `TopicArn` sea el configurado antes de procesar (descarta y registra el resto).
3. Correlaciona por el `mail.messageId` de SES (guardado como `EmailMessage.ProviderMessageId`, índice único) o por el tag `message_id` enviado (ver `email-sending`). El tenant sale del mensaje encontrado, nunca del payload.
4. Mapeo de tipos:

| Evento SES | EmailMessage | Efectos |
|---|---|---|
| Send | `Sent` (si estaba `Queued`) | — |
| Delivery | `Delivered` | stats.delivered++ |
| Bounce (Permanent) | `Bounced` | `EmailBounced` → supresión global; contacto `Bounced` |
| Bounce (Transient) | sin cambio | solo `DeliveryEvent` |
| Complaint | `Complained` | `EmailComplained` → supresión global; contacto `Complained` |
| Reject | `Rejected` | — |
| DeliveryDelay | sin cambio | solo `DeliveryEvent` |
| Open / Click | sin cambio | stats de únicos (primera vez por mensaje) |

5. Idempotencia: cada evento guarda su id de notificación SNS (`MessageId` del envelope) con índice único en `delivery_events`. Si ya existe, termina sin efectos.
6. Las transiciones de estado son monotónicas: un evento atrasado nunca retrocede el estado (por ejemplo, `Delivery` después de `Bounced` se ignora).
7. Actualiza `CampaignStats` de forma incremental en la misma transacción y emite progreso por SignalR (ver `email-campaigns`, `realtime`).
8. Errores transitorios de BD → reintento; payload inválido → cola de errores sin reintento (ver `background-messaging`).
9. `delivery_events` es particionada por mes: inserta siempre con `OccurredAt` del evento.

## Ejemplo
```csharp
// Modules/Sending/SesNotificationHandler.cs
internal static class SesNotificationHandler
{
    public static async Task Handle(SesNotification n, AppDbContext db, IOptions<SesOptions> options, CancellationToken ct)
    {
        if (n.TopicArn != options.Value.EventsTopicArn) return;
        if (await db.DeliveryEvents.AnyAsync(e => e.NotificationId == n.NotificationId, ct)) return;

        var message = await db.EmailMessages.IgnoreQueryFilters() // el tenant aún no se conoce: se toma del mensaje encontrado
            .SingleOrDefaultAsync(m => m.ProviderMessageId == n.Mail.MessageId, ct);
        if (message is null) return;

        message.Apply(n.ToDeliveryEvent()); // transición monotónica + Raise(...) de eventos de dominio
        db.DeliveryEvents.Add(DeliveryEvent.From(message, n));
        await db.SaveChangesAsync(ct);
    }
}
```
(El uso de `IgnoreQueryFilters()` aquí es la única excepción justificada: el contexto del Worker no tiene tenant hasta resolver el mensaje. Se documenta con un comentario, ver `multitenancy`.)

## Prohibido
- Exponer un webhook HTTP público para SNS (se decidió SNS → SQS).
- Confiar en el tenant o en el estado que vengan en el payload.
- Contar eventos duplicados en estadísticas.
- Retroceder el estado de un `EmailMessage`.

## Verificación
- Test: el mismo evento dos veces → un solo `DeliveryEvent` y stats sin duplicar.
- Test: `Bounce Permanent` → mensaje `Bounced` + supresión global.
- Test: `Delivery` posterior a `Bounced` no cambia el estado.
- Test: `TopicArn` desconocido → descartado sin efectos.
