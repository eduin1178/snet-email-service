---
name: domain-events
description: Eventos de dominio (internos al módulo) y eventos de integración (Contracts, entre módulos) publicados por Wolverine al guardar con EF Core. Úsala cuando un cambio deba disparar efectos secundarios o avisar a otro módulo.
---

# Eventos de dominio e integración

## Cuándo usarla
- Un cambio de estado debe provocar efectos (encolar trabajo, notificar, recalcular).
- Otro módulo necesita reaccionar a algo que pasó en este módulo.

## Reglas
1. **Evento de dominio**: `public sealed record <Entity><Hecho>DomainEvent(...) : IDomainEvent`, en el módulo. Es `public` porque Wolverine solo enruta y genera código para tipos públicos; que solo lo escuchen handlers del mismo módulo lo verifican los tests de arquitectura.
2. **Evento de integración**: `public sealed record <Entity><Hecho>(...) : IIntegrationEvent` en `Contracts/`. Es el único que escuchan otros módulos. Contiene IDs y datos mínimos, nunca entidades.
3. Nombres en pasado: `ProjectArchived`, `InvoicePaid`.
4. La entidad levanta el evento con `Raise(...)`. Wolverine lo publica al guardar (`PublishDomainEventsFromEntityFrameworkCore<Entity, IDomainEvent>`): dentro de un handler de Wolverine de forma automática y en un caso de uso solo si guarda con `IDbContextOutbox<AppDbContext>.SaveChangesAndFlushMessagesAsync` (ver `use-cases`).
4b. El handler de un evento es `public static class <Entity><Hecho>Handler` (no `...DomainEventHandler`: el analizador CA1711 prohíbe el sufijo `EventHandler`). Corre en el Worker.
5. Los mensajes se persisten en el outbox en la misma transacción que los cambios: o se guarda todo o nada.
6. Un handler de dominio que debe avisar a otros módulos publica (o retorna como mensaje en cascada) el evento de integración.
7. Handlers de eventos son idempotentes (pueden recibir el mismo evento dos veces).
8. Eventos inmutables y versionables: agregar campos opcionales, nunca renombrar ni quitar.

## Ejemplo
```csharp
// Modules/Projects/ProjectArchivedDomainEvent.cs
public sealed record ProjectArchivedDomainEvent(Guid ProjectId) : IDomainEvent;

// Modules/Projects/Contracts/ProjectArchived.cs
public sealed record ProjectArchived(Guid ProjectId, Guid TenantId) : IIntegrationEvent;

// Modules/Projects/ProjectArchivedHandler.cs
public static class ProjectArchivedHandler
{
    // El mensaje retornado se publica en cascada (outbox)
    public static async Task<ProjectArchived> Handle(
        ProjectArchivedDomainEvent e, AppDbContext db, CancellationToken ct)
    {
        var tenantId = await db.Set<Project>().Where(p => p.Id == e.ProjectId)
            .Select(p => p.TenantId).SingleAsync(ct);
        return new ProjectArchived(e.ProjectId, tenantId);
    }
}

// Modules/Invoices/ProjectArchivedHandler.cs (otro módulo, usa solo Contracts)
public static class ProjectArchivedHandler
{
    public static Task Handle(ProjectArchived e, AppDbContext db, CancellationToken ct) => /* ... */;
}
```

## Prohibido
- Publicar con `IMessageBus` antes de `SaveChangesAsync` fuera del outbox.
- Que otro módulo escuche un `IDomainEvent` ajeno.
- Eventos con entidades o grafos de objetos.
- Llamar directamente al handler de otro módulo en vez de publicar.

## Verificación
- Test de integración con tracked session de Wolverine que verifica el evento publicado (ver `backend-integration-tests`).
- `architecture-tests`: ningún módulo depende de `IDomainEvent` de otro.
