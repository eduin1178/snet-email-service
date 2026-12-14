---
name: email-deliverability
description: Entregabilidad y reputación de envío: lista de supresión global y por tenant, desuscripción one-click, dominios de envío (compartido y propio verificado con DKIM/SPF/DMARC en SES) y umbrales de rebotes y quejas que pausan envíos. Úsala al trabajar en los módulos Suppressions o SendingDomains, o en cualquier regla que afecte a quién y desde dónde se envía.
---

# Entregabilidad

## Cuándo usarla
- Al implementar supresiones, desuscripción o el endpoint one-click.
- Al registrar o verificar dominios de envío.
- Al implementar métricas de reputación y pausas automáticas.

## Reglas
1. **Supresión** (módulo Suppressions):
   - Global (`TenantId = null`): rebotes permanentes y quejas → nadie de la plataforma vuelve a enviar a esa dirección.
   - Por tenant: desuscripciones y supresiones manuales del tenant.
   - Se alimenta de `EmailBounced` (solo `Permanent`) y `EmailComplained` (ver `email-ses-events`) y de `ContactUnsubscribed`.
   - Todo envío consulta `ISuppressionsApi` antes de llamar al proveedor (ver `email-sending`).
2. **Desuscripción one-click** (RFC 8058):
   - Endpoint público `POST /u/{token}` que acepta `List-Unsubscribe=One-Click` sin login ni confirmación.
   - `GET /u/{token}` muestra una página de confirmación (no desuscribe en GET).
   - El token es firmado (Data Protection) y contiene `tenantId`, `contactId` y `messageId`; no expone datos.
3. **Dominios de envío** (módulo SendingDomains):
   - Por defecto, el tenant envía desde el dominio compartido de la plataforma.
   - Dominio propio: crear la identidad en SES (SESv2 `CreateEmailIdentity` con Easy DKIM) y mostrar los registros DKIM (CNAME), SPF y DMARC a configurar.
   - Un job recurrente de Wolverine consulta el estado (`GetEmailIdentity`) de los dominios `Pending` y levanta `SendingDomainVerified` al verificarse.
   - Solo se puede enviar con `From` de un dominio `Verified` del tenant o del compartido (`ISendingDomainsApi`).
4. **Reputación**: calcula por tenant las tasas de rebote y de queja sobre una ventana móvil. Por encima del umbral de advertencia → notificar; por encima del crítico → pausar campañas del tenant y auditar `deliverability.tenant.paused`. Los umbrales vienen de configuración (referencia SES: rebotes < 5 %, quejas < 0,1 %).
5. Audita: `suppressions.address.added/removed`, `sendingdomains.domain.verified/failed`.
6. Reactivar una dirección suprimida globalmente solo lo puede hacer un SuperAdmin, con motivo (ver `authorization`).

## Ejemplo
```csharp
// Modules/Suppressions/EmailBouncedHandler.cs
internal static class EmailBouncedHandler
{
    public static async Task Handle(EmailBounced evt, AppDbContext db, IAuditLog audit, CancellationToken ct)
    {
        if (evt.BounceType != BounceType.Permanent) return;

        var address = EmailAddress.Normalize(evt.Recipient);
        var exists = await db.Suppressions.AnyAsync(s => s.TenantId == null && s.Address == address, ct);
        if (exists) return; // idempotente

        db.Suppressions.Add(Suppression.Global(address, SuppressionReason.HardBounce, evt.MessageId));
        audit.RecordBusiness("suppressions.address.added", nameof(Suppression), evt.MessageId, new { reason = "hard_bounce" });
        await db.SaveChangesAsync(ct);
    }
}
```

## Prohibido
- Enviar a una dirección suprimida, o permitir que un tenant quite una supresión global.
- Desuscribir con un GET (los escáneres de enlaces lo dispararían).
- Tokens de desuscripción con IDs en claro o sin firma.
- Permitir `From` de un dominio no verificado.
- Suprimir por rebotes transitorios.

## Verificación
- Test: rebote permanente → supresión global; rebote transitorio → sin supresión.
- Test: `POST /u/{token}` desuscribe sin autenticación; token alterado → 400.
- Test: enviar con dominio `Pending` → error de validación.
- Test: superar el umbral crítico pausa las campañas del tenant.
