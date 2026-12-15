---
name: architecture-tests
description: Tests de arquitectura y convenciones con ArchUnitNET y reflexión (aislamiento entre módulos, hosts sin lógica, permisos declarados, filtros de tenant). Úsala al crear un módulo o al agregar una regla de diseño verificable.
---

# Tests de arquitectura y convenciones

## Cuándo usarla
- Crear un módulo nuevo (agregarlo a las reglas).
- Convertir una regla del proyecto en verificación automática que bloquee el PR.

## Reglas
1. Proyecto `tests/ArchitectureTests`. La arquitectura se carga una vez (`static readonly Architecture`).
2. **Aislamiento de módulos**: tipos de `Core.Modules.<A>` no dependen de `Core.Modules.<B>` salvo `Core.Modules.<B>.Contracts`.
3. **Kernel limpio**: `Core.Shared` no depende de `Core.Modules` ni de `Core.Infrastructure`.
4. **Hosts delgados**: `Api`, `Worker` y `MigrationService` no contienen tipos que dependan de `AppDbContext` ni de entidades (la lógica del MigrationService vive en Core).
5. **Encapsulamiento**: entidades, handlers de casos de uso, validadores y configuraciones de EF son `internal`. **Excepción documentada**: los handlers de mensajes de Wolverine y sus mensajes son `public`, porque Wolverine solo descubre tipos públicos (hay un test que lo exige).
6. **Convenciones (tests por reflexión/endpoints)**:
   - Todo endpoint tiene metadata de autorización (`RequirePermission`) o `AllowAnonymous` (se inspecciona `EndpointDataSource` en un test con `WebApplicationFactory`).
   - Toda tool MCP tiene `[Authorize]` y anotaciones.
   - Toda entidad `ITenantOwned` tiene query filter en el modelo de EF.
   - Toda entidad `IAuditable` está cubierta por el interceptor de auditoría.
7. Mensajes de fallo con `.Because("...")` en español explicando la regla.
8. Cuando una regla tenga una excepción legítima, se documenta en el test, nunca se desactiva el test.

## Ejemplo
```csharp
using static ArchUnitNET.Fluent.ArchRuleDefinition;

public sealed class ModuleRulesTests
{
    private static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(typeof(AppDbContext).Assembly, typeof(Program).Assembly).Build();

    [Theory]
    [InlineData("Projects", "Invoices")]
    [InlineData("Invoices", "Projects")]
    public void Module_ShouldOnlyUseContractsOfOtherModules(string module, string other)
    {
        // ResideInNamespace es coincidencia exacta; OrBelow incluye sub-namespaces
        Types().That().ResideInNamespaceOrBelow($"Core.Modules.{module}")
            .Should().NotDependOnAny(Types().That()
                .ResideInNamespaceOrBelow($"Core.Modules.{other}")
                .And().DoNotResideInNamespace($"Core.Modules.{other}.Contracts"))
            .Because("los módulos solo se comunican por Contracts")
            .Check(Architecture);
    }
}
```

## Prohibido
- Marcar tests de arquitectura como `Skip`.
- Reglas que dependan de nombres de archivo en vez de namespaces/tipos.
- Relajar una regla para que un cambio compile.

## Verificación
- `dotnet test tests/ArchitectureTests` en verde; corre en CI y bloquea el PR.
