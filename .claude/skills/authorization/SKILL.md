---
name: authorization
description: Autorización por permisos (constantes por módulo, roles fijos Admin/Editor/Viewer, SuperAdmin de plataforma, RequirePermission, policies dinámicas, scopes OAuth). Úsala al proteger endpoints, tools MCP o acciones de UI.
---

# Autorización por permisos

## Cuándo usarla
- Crear un endpoint, tool MCP o pantalla que requiera control de acceso.
- Agregar un permiso nuevo o cambiar qué rol lo tiene.

## Reglas
1. El código autoriza **siempre por permiso**, nunca por rol.
2. Permisos como constantes en `Modules/<M>/Contracts/<Module>Permissions.cs` con formato `"<module>.<acción>"` (`projects.read`, `projects.archive`).
3. Roles fijos de tenant (Admin, Editor, Viewer) se mapean a permisos en `Core.Infrastructure.Auth.RolePermissions`. Agregar un permiso implica asignarlo a los roles en ese mapa.
4. Rol de plataforma `SuperAdmin`: gestiona tenants y planes; **no** tiene permisos de tenant salvo en suplantación (ver `multitenancy`).
5. Claims: `tenant_id`, un `permission` por permiso efectivo, `impersonator_id` si hay suplantación.
6. Endpoints: `.RequirePermission(<Module>Permissions.X)`; sin autenticación solo con `.AllowAnonymous()` explícito.
7. Tools MCP: `[Authorize(Policy = <Module>Permissions.X)]`. Permisos efectivos = permisos del usuario ∩ scopes otorgados (`mcp:read` lectura, `mcp:write` crear/editar, `mcp:send` acciones de alto impacto).
8. API keys: permisos propios ⊆ permisos del creador.
9. Policies dinámicas: el `IAuthorizationPolicyProvider` crea una policy por nombre de permiso que exige el claim `permission`.
10. Autorización de recurso (¿este objeto es del tenant?) la garantiza el filtro de tenant; reglas extra (dueño del recurso) en el handler con `Result` Forbidden.
11. Frontend oculta lo no permitido (`usePermission`), pero la seguridad la impone siempre el backend.

## Ejemplo
```csharp
public static class ProjectsPermissions
{
    public const string Read = "projects.read";
    public const string Create = "projects.create";
    public const string Archive = "projects.archive";
}

// RolePermissions
[TenantRole.Editor] = [ProjectsPermissions.Read, ProjectsPermissions.Create],
[TenantRole.Admin]  = [ProjectsPermissions.Read, ProjectsPermissions.Create, ProjectsPermissions.Archive],

// Endpoint
.RequirePermission(ProjectsPermissions.Archive);
```

## Prohibido
- `[Authorize(Roles = "...")]` o `User.IsInRole(...)` en código de negocio.
- Strings de permiso literales fuera de `<Module>Permissions`.
- Endpoints o tools sin declaración de autorización.
- Confiar en que la UI oculte acciones como control de acceso.

## Verificación
- Test de convención: todo endpoint/tool declara permiso o `AllowAnonymous`.
- Integración: 403 para un rol sin el permiso; 403 para token OAuth sin el scope.
