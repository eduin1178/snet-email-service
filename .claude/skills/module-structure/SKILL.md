---
name: module-structure
description: Estructura de un módulo del monolito modular (carpetas, IModule, Contracts y reglas entre módulos). Úsala al crear un módulo nuevo o al decidir dónde va un archivo del backend.
---

# Estructura de módulos

## Cuándo usarla
- Crear un módulo nuevo en `src/Core/Modules/`.
- Decidir dónde ubicar una entidad, caso de uso, handler de mensajes o tool MCP.
- Un módulo necesita datos o reacciones de otro módulo.

## Reglas
1. Todo el código de negocio vive en `src/Core`. `Api`, `Worker` y `MigrationService` son hosts delgados: solo configuran y llaman a `Core`.
2. Un módulo = una carpeta `src/Core/Modules/<Module>/` con namespace `Core.Modules.<Module>`.
3. Las entidades del módulo viven en su carpeta y son `internal`.
4. Un caso de uso = un archivo (ver skill `use-cases`).
5. Lo público del módulo va **solo** en `Contracts/`: interfaz `I<Module>Api`, eventos de integración, `<Module>Permissions` y DTOs que otros módulos consumen.
6. Otro módulo solo puede usar `Core.Modules.<Module>.Contracts`. Nunca entidades, handlers ni configuraciones ajenas. `internal` no lo impide (mismo assembly): lo garantiza la skill `architecture-tests`.
7. Cada módulo tiene `<Module>Module.cs` que implementa `IModule`: registra servicios y mapea su grupo de endpoints.
8. Los módulos se registran explícitamente en `Program.cs` (sin escaneo de assemblies).
9. Código transversal: `Core.Shared` (kernel) y `Core.Infrastructure.<Area>`. Nada de negocio en `Infrastructure`.

## Ejemplo
```
src/Core/Modules/Projects/
  Contracts/
    IProjectsApi.cs            // public: consultas para otros módulos
    ProjectArchived.cs         // public: evento de integración
    ProjectsPermissions.cs     // public: constantes de permisos
  Mcp/ProjectsTools.cs         // tools MCP (skill mcp-server)
  Project.cs                   // internal: entidad
  ProjectConfiguration.cs      // internal: EF Core
  ProjectErrors.cs             // internal: errores
  CreateProject.cs             // caso de uso
  ArchiveProject.cs
  ProjectArchivedHandler.cs    // handler Wolverine
  ProjectsModule.cs            // IModule
```
```csharp
internal sealed class ProjectsModule : IModule
{
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<CreateProject.Handler>();
        services.AddScoped<IProjectsApi, ProjectsApi>();
    }

    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/projects").WithTags("Projects");
        CreateProject.Map(group);
        ArchiveProject.Map(group);
    }
}
```

## Prohibido
- Referenciar `Core.Modules.<Otro>` fuera de `.Contracts`.
- Carpetas por tipo técnico dentro del módulo (`Handlers/`, `Validators/`, `Dtos/`).
- Lógica de negocio en `Api`, `Worker` o `Infrastructure`.
- Compartir entidades entre módulos; si dos módulos necesitan el dato, uno expone un contrato.

## Verificación
- `architecture-tests` en verde.
- El módulo está listado en `Program.cs` de Api (y Worker si tiene handlers de mensajes).
