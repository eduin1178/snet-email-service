---
name: email-campaigns
description: Ciclo de vida de campañas de envío masivo (borrador, programación, envío por lotes, pausa, cancelación, finalización), fan-out con Wolverine, progreso en tiempo real y estadísticas agregadas. Úsala al implementar cualquier caso de uso, mensaje o pantalla del módulo Campaigns.
---

# Campañas

## Cuándo usarla
- Al crear casos de uso de Campaigns (crear, programar, pausar, reanudar, cancelar, consultar estadísticas).
- Al escribir los mensajes y handlers del envío masivo.
- Al mostrar el progreso de una campaña en el frontend.

## Reglas
1. Las transiciones de estado viven en `Campaign` y devuelven `Result` (estados en `email-domain`).
2. Programar: `campaign.Schedule(at, clock)` levanta `CampaignScheduledDomainEvent`; su handler hace `bus.ScheduleAsync(new StartCampaign(id), at)`. Todo va por el outbox en la misma transacción que el cambio de estado (ver `domain-events`, `background-messaging`).
3. `StartCampaign` resuelve destinatarios **por páginas keyset** con `IContactsApi`, descarta suprimidos con `ISuppressionsApi.FilterSuppressedAsync` y publica `SendCampaignBatch(CampaignId, ContactIds[])` de tamaño fijo (configurable, por ejemplo 500).
4. `SendCampaignBatch` crea los `EmailMessage` (`Queued`) del lote y publica un `SendEmailMessage` por cada uno (ver `email-sending`). Nunca envía directamente.
5. Antes de procesar un lote, verifica el estado: si la campaña está `Paused` o `Cancelled`, termina sin hacer nada (los lotes pendientes se descartan o se reprograman al reanudar).
6. Idempotencia: un lote se identifica por `(CampaignId, BatchNumber)`; reprocesarlo no duplica mensajes (índice único `campaign_id + contact_id` en `email_messages`).
7. Al terminar todos los lotes → `Sent` y evento de integración `CampaignCompleted`.
8. Estadísticas en `CampaignStats` (enviados, entregados, rebotes, quejas, aperturas únicas, clics únicos), actualizadas incrementalmente por los handlers de `email-ses-events`. Nunca se cuentan en caliente.
9. El progreso se emite por SignalR al grupo `tenant:{id}` con throttling (máximo 1 actualización por segundo por campaña) (ver `realtime`).
10. Programar y enviar exige `CampaignsPermissions.Send`; desde MCP además el scope `mcp:send` y confirmación (ver `email-mcp-catalog`).
11. Audita `campaigns.campaign.scheduled`, `.paused`, `.cancelled`, `.completed` (ver `auditing`).

## Ejemplo
```csharp
// Modules/Campaigns/StartCampaignHandler.cs
internal static class StartCampaignHandler
{
    public static async Task Handle(StartCampaign msg, AppDbContext db, IContactsApi contacts,
        ISuppressionsApi suppressions, IMessageBus bus, IOptions<CampaignOptions> options, CancellationToken ct)
    {
        var campaign = await db.Campaigns.SingleOrDefaultAsync(c => c.Id == msg.CampaignId, ct);
        if (campaign is null || campaign.Status != CampaignStatus.Scheduled) return;

        campaign.MarkSending();
        var batch = 0;
        await foreach (var page in contacts.GetRecipientPagesAsync(campaign.AudienceId, options.Value.BatchSize, ct))
        {
            var allowed = await suppressions.FilterSuppressedAsync(page, ct);
            await bus.PublishAsync(new SendCampaignBatch(campaign.Id, ++batch, allowed));
        }
        campaign.SetTotalBatches(batch);
        await db.SaveChangesAsync(ct); // con el outbox de Wolverine, mensajes y estado se confirman juntos
    }
}
```

## Prohibido
- Enviar todos los correos de una campaña en un solo handler o en un request HTTP.
- Cargar todos los contactos en memoria (`ToListAsync` sobre la audiencia completa).
- Publicar mensajes fuera del outbox (`IMessageBus` sin transacción de EF Core).
- Calcular estadísticas con `COUNT` sobre `delivery_events` en cada consulta.

## Verificación
- Tests unitarios de cada transición válida e inválida de `Campaign`.
- Test de integración: programar → `StartCampaign` agendado; cancelar antes → no se crean mensajes.
- Test: reprocesar un `SendCampaignBatch` no duplica `EmailMessage`.
- Test: contactos suprimidos no reciben mensaje.
- El progreso llega solo al grupo del tenant dueño.
