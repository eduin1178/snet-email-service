---
name: background-messaging
description: Trabajo en segundo plano con Wolverine (handlers de mensajes, outbox, colas, reintentos por excepción, rate limit, mensajes programados y recurrentes). Úsala al procesar algo de forma asíncrona en el Worker.
---

# Mensajería en segundo plano (Wolverine)

## Cuándo usarla
- Trabajo lento, masivo o que depende de servicios externos.
- Programar algo para el futuro o de forma recurrente.
- Consumir colas externas (SQS en producción).

## Reglas
1. Mensaje = `sealed record` con IDs y datos mínimos. Comandos en imperativo (`ProcessInvoiceBatch`), eventos en pasado.
2. Handler = `internal static class <Message>Handler` con `Handle`/`HandleAsync` en el módulo; dependencias como parámetros del método.
3. Desde HTTP se publica **solo** vía outbox: evento de dominio o `IDbContextOutbox<AppDbContext>` + `SaveChangesAndFlushMessagesAsync`. Nunca `IMessageBus` suelto antes de guardar.
4. En handlers, retorna mensajes en cascada en vez de publicarlos a mano.
5. Handlers idempotentes: comprueban estado antes de actuar.
6. Trabajo masivo: divide en lotes (un mensaje por lote), nunca un handler que procesa millones de filas.
7. Políticas de error por tipo de excepción en la configuración de Wolverine: transitorias → `RetryWithCooldown` + `ScheduleRetry`; permanentes → `MoveToErrorQueue` sin reintentos.
8. Límites de servicios externos con `RateLimit` por tipo de mensaje y `MaximumParallelMessages` por cola.
9. Programados: `ScheduleAsync(msg, fecha)`. Recurrentes: `opts.Schedules.ScheduleRecurring<T>("cron")`.
10. Tenant: el `TenantId` viaja en el envelope (`DeliveryOptions.TenantId`) y el handler lo usa para el contexto (ver `multitenancy`).
11. Los handlers corren en `Worker`; desarrollo local usa colas de PostgreSQL, producción SQS para colas externas.

## Ejemplo
```csharp
public sealed record GenerateProjectReport(Guid ProjectId);

internal static class GenerateProjectReportHandler
{
    public static async Task<ProjectReportGenerated?> Handle(
        GenerateProjectReport msg, AppDbContext db, IFileStorage storage, CancellationToken ct)
    {
        var project = await db.Set<Project>().FirstOrDefaultAsync(p => p.Id == msg.ProjectId, ct);
        if (project is null || project.ReportKey is not null) return null; // idempotente
        // ... generar, subir, project.AttachReport(key)
        return new ProjectReportGenerated(project.Id);
    }
}

// Configuración (Core.Infrastructure)
opts.OnException<TimeoutException>()
    .RetryWithCooldown(100.Milliseconds(), 1.Seconds())
    .Then.ScheduleRetry(30.Seconds(), 2.Minutes())
    .Then.MoveToErrorQueue();
```

## Prohibido
- `Task.Run`, `BackgroundService` propios o timers para trabajo de negocio.
- Publicar mensajes fuera del outbox desde código transaccional.
- Mensajes con entidades o payloads enormes (usa IDs o `IFileStorage`).
- Reintentar errores permanentes.

## Verificación
- Test con tracked session (`InvokeMessageAndWaitAsync`) que verifica efecto y mensajes en cascada.
- Política de error definida para cada excepción externa esperada.
