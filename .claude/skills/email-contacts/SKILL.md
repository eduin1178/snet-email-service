---
name: email-contacts
description: Gestión de contactos, listas y segmentos, importación masiva desde CSV, estado de suscripción y consentimiento, deduplicación y exportación segura. Úsala al implementar cualquier caso de uso, job o pantalla del módulo Contacts.
---

# Contactos, listas y segmentos

## Cuándo usarla
- Al crear casos de uso de Contacts (alta, edición, baja, listas, segmentos).
- Al implementar la importación CSV o la exportación.
- Al resolver destinatarios para una campaña (`IContactsApi`).

## Reglas
1. El email se normaliza (trim, parte de dominio en minúsculas) con `EmailAddress.Normalize` y es **único por tenant** (índice único `tenant_id + normalized_email`).
2. Estado de suscripción: `Subscribed`, `Unsubscribed`, `Bounced`, `Complained`. Solo `Subscribed` recibe campañas. Los transaccionales ignoran este estado, pero respetan la supresión (ver `email-deliverability`).
3. Guarda el consentimiento: origen (`Import`, `Api`, `Form`, `Manual`) y fecha.
4. Importación CSV:
   - Sube el archivo con `IFileStorage` (ver `file-storage`), con límite de tamaño y tipo validados.
   - Procésalo en el Worker con un mensaje `ImportContacts(FileKey, ListId)` (ver `background-messaging`). Desde MCP se expone como Task (ver `mcp-server`).
   - Lee por streaming, valida fila a fila y hace upsert por lotes. Genera un reporte de filas rechazadas.
5. Listas: relación muchos a muchos `contact_list_members`. Segmentos: filtro guardado (JSON validado) que se traduce a una query de EF Core al resolverse; nunca SQL armado con texto del usuario.
6. Resolución de destinatarios: `IContactsApi.GetRecipientPagesAsync` con paginación **keyset** por `Id` (Guid v7 ordenable) (ver `persistence`).
7. Exportación CSV: escapa cualquier celda que empiece por `=`, `+`, `-`, `@`, tab o CR (anteponer `'`) para evitar inyección de fórmulas.
8. Desuscribir levanta `ContactUnsubscribed` (evento de integración) y audita `contacts.contact.unsubscribed`.
9. Las importaciones y exportaciones se auditan (`contacts.import.completed`, `contacts.export.created`).

## Ejemplo
```csharp
// Modules/Contacts/Contracts/EmailAddress.cs
public static class EmailAddress
{
    public static string Normalize(string email)
    {
        var trimmed = email.Trim();
        var at = trimmed.LastIndexOf('@');
        return at < 0 ? trimmed : string.Concat(trimmed.AsSpan(0, at + 1), trimmed[(at + 1)..].ToLowerInvariant());
    }
}

// Exportación segura
internal static class CsvSafe
{
    private static readonly char[] Dangerous = ['=', '+', '-', '@', '\t', '\r'];

    public static string Cell(string? value) =>
        string.IsNullOrEmpty(value) || Array.IndexOf(Dangerous, value[0]) < 0 ? value ?? "" : "'" + value;
}
```

## Prohibido
- Importar el CSV dentro del request HTTP o cargarlo completo en memoria.
- Comparar emails sin normalizar.
- Paginación offset sobre contactos para resolver audiencias.
- Construir filtros de segmento concatenando SQL.
- Borrar físicamente un contacto con historial de envíos (se anonimiza).

## Verificación
- Test: importar el mismo email con distinta capitalización de dominio no duplica.
- Test: fila inválida queda en el reporte de rechazos y no detiene la importación.
- Test: exportación con celda `=cmd` sale escapada.
- Test de aislamiento: el tenant B no ve contactos ni listas del tenant A.
