---
name: realtime
description: Notificaciones en tiempo real con SignalR (hub NotificationsHub, backplane Redis, grupos por tenant, emisión desde el Worker y consumo en el frontend con TanStack Query). Úsala al mostrar progreso o cambios en vivo.
---

# Tiempo real (SignalR)

## Cuándo usarla
- Mostrar progreso de procesos largos o cambios hechos por el Worker.
- Avisar a la UI que debe refrescar datos.

## Reglas
1. Un solo hub: `NotificationsHub` en `/hubs/notifications` (Api), con `[Authorize]`.
2. Backplane Redis (`AddSignalR().AddStackExchangeRedis(...)`) en Api **y** Worker, para que el Worker emita vía `IHubContext<NotificationsHub>`.
3. Al conectar, el hub agrega la conexión al grupo `tenant:{tenantId}` del tenant activo. Opcional: grupo por recurso `project:{id}` tras verificar permiso.
4. Emite siempre a grupos de tenant/recurso, nunca `Clients.All`.
5. Mensajes = nombre de evento kebab-case + payload mínimo (IDs, contadores). La UI vuelve a pedir datos completos por HTTP.
6. Emite después de confirmar la transacción (en un handler de mensaje, no antes de `SaveChangesAsync`).
7. Progreso de procesos masivos: limita la frecuencia (p. ej. cada N elementos o cada segundo).
8. Frontend: conexión única en `src/lib/realtime.ts` con reconexión automática; cada módulo tiene un hook que escucha sus eventos y actualiza o invalida la caché de TanStack Query.

## Ejemplo
```csharp
[Authorize]
public sealed class NotificationsHub(ITenantContext tenant) : Hub
{
    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"tenant:{tenant.TenantId}");
        await base.OnConnectedAsync();
    }
}

internal static class ProjectProgressHandler
{
    public static Task Handle(ProjectProgressChanged e, IHubContext<NotificationsHub> hub, CancellationToken ct) =>
        hub.Clients.Group($"tenant:{e.TenantId}")
           .SendAsync("project-progress", new { e.ProjectId, e.Done, e.Total }, ct);
}
```
```ts
// src/modules/projects/hooks/use-project-progress.ts
useRealtimeEvent('project-progress', (p: { projectId: string }) =>
  queryClient.invalidateQueries({ queryKey: getGetProjectQueryKey(p.projectId) }))
```

## Prohibido
- `Clients.All` o grupos sin tenant.
- Enviar datos sensibles o entidades completas por el hub.
- Hubs por módulo; usa el hub único con eventos con nombre.
- Polling en la UI cuando existe un evento de tiempo real.

## Verificación
- La conexión solo recibe eventos de su tenant (test de integración con dos tenants).
