---
name: multitenancy
description: Multi-tenancy con base de datos compartida (ITenantOwned, ITenantContext, filtro global EF Core, interceptor, propagación a mensajes, suplantación de SuperAdmin). Úsala al crear entidades, consultas, mensajes o funciones de plataforma.
---

# Multi-tenancy (BD compartida)

## Cuándo usarla
- Crear una entidad de datos de tenant o una de plataforma.
- Escribir handlers de mensajes, jobs o consultas fuera de una petición HTTP.
- Funciones de SuperAdmin o suplantación.

## Reglas
1. Toda entidad de datos de tenant implementa `ITenantOwned`. Entidades de plataforma (tenants, planes, usuarios globales) no.
2. `ITenantContext` es la única fuente del tenant actual. En HTTP sale del claim `tenant_id` (cookie, token) o de la API key; en mensajes, del `TenantId` del envelope de Wolverine.
3. `AppDbContext` aplica un filtro global `e.TenantId == tenantContext.TenantId` a todo `ITenantOwned`. El interceptor `TenantInterceptor` asigna `TenantId` al insertar y **rechaza** modificar entidades de otro tenant.
4. Sin tenant en contexto, las consultas a `ITenantOwned` no devuelven nada (falla cerrado).
5. Un recurso de otro tenant responde **404**, nunca 403 (no revelar existencia).
6. Al publicar mensajes para un tenant: `new DeliveryOptions { TenantId = tenantId.ToString() }` (o lo propaga el outbox desde el contexto actual).
7. Jobs de plataforma que recorren todos los tenants iteran explícitamente y establecen el contexto por tenant; nunca desactivan el filtro global.
8. **Suplantación**: solo SuperAdmin; requiere motivo, dura un tiempo limitado, agrega claims `tenant_id` + `impersonator_id`, la UI muestra un banner y todo queda auditado con `ImpersonatorId`.
9. Claves de caché, grupos de SignalR y rutas de archivos incluyen el tenantId.
10. Índices de tablas de tenant empiezan por `tenant_id`.

## Ejemplo
```csharp
// AppDbContext.OnModelCreating
foreach (var type in modelBuilder.Model.GetEntityTypes()
             .Where(t => typeof(ITenantOwned).IsAssignableFrom(t.ClrType)))
{
    modelBuilder.Entity(type.ClrType).HasQueryFilter(
        BuildTenantFilter(type.ClrType)); // e => ((ITenantOwned)e).TenantId == _tenant.TenantId
}

// Test de aislamiento (integración)
var projectId = await CreateProjectAs(tenantA);
var response = await ClientFor(tenantB).GetAsync($"/api/v1/projects/{projectId}");
response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
```

## Prohibido
- Recibir `tenantId` en el body o query de un request de tenant (siempre del contexto).
- `IgnoreQueryFilters()` fuera de código de plataforma auditado.
- SQL manual sin `WHERE tenant_id = @tenantId`.
- Caché, archivos o eventos sin tenantId.

## Verificación
- Cada endpoint de lectura/escritura tiene test de aislamiento entre dos tenants.
- Test de convención: toda entidad `ITenantOwned` tiene filtro global.
