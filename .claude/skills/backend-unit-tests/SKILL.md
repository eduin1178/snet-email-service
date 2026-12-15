---
name: backend-unit-tests
description: Tests unitarios del backend con xUnit v3 y Shouldly (reglas de entidades, validadores, lógica pura, FakeTimeProvider). Úsala al probar lógica que no necesita base de datos ni HTTP.
---

# Tests unitarios (backend)

## Cuándo usarla
- Probar métodos de entidades, validadores, mapeos y lógica pura.
- Cada regla de negocio nueva en una entidad.

## Reglas
1. Proyecto `tests/UnitTests`, espejo de carpetas de `Core` (`Modules/Projects/ProjectTests.cs`).
2. xUnit v3 (`[Fact]`, `[Theory]` + `[InlineData]`) y aserciones solo con Shouldly.
3. Nombre del test: `Metodo_Escenario_ResultadoEsperado` (`Archive_WhenAlreadyArchived_ReturnsError`).
4. Estructura Arrange / Act / Assert separada por línea en blanco; un comportamiento por test.
5. Cubre el caso válido y **cada** error de la regla (`Result.IsFailure` + `Error` exacto).
6. Hora con `FakeTimeProvider` o fecha fija pasada como parámetro; nada de hora real.
7. Validadores: probar con `TestValidate` o `Validate` y comprobar el campo que falla.
8. Sin BD, red ni sistema de archivos. Si lo necesitas, es un test de integración.
9. Sin mocks para entidades ni value objects; mocks solo de puertos externos si es imprescindible.
10. `Core` expone internals al proyecto con `InternalsVisibleTo("UnitTests")`.

## Ejemplo
```csharp
public sealed class ProjectTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Archive_WhenActive_SetsArchivedAndRaisesEvent()
    {
        var project = Project.Create(Guid.CreateVersion7(), "Demo").Value;

        var result = project.Archive(Now);

        result.IsSuccess.ShouldBeTrue();
        project.ArchivedAt.ShouldBe(Now);
        project.DomainEvents.ShouldContain(e => e is ProjectArchivedDomainEvent);
    }

    [Fact]
    public void Archive_WhenAlreadyArchived_ReturnsError()
    {
        var project = Project.Create(Guid.CreateVersion7(), "Demo").Value;
        project.Archive(Now);

        var result = project.Archive(Now);

        result.Error.ShouldBe(ProjectErrors.AlreadyArchived);
    }
}
```

## Prohibido
- `Assert.*` de xUnit o FluentAssertions (usar Shouldly).
- Tests que dependen del orden o de la hora real.
- Lógica condicional dentro de los tests.
- Probar detalles privados en vez de comportamiento.

## Verificación
- `dotnet test tests/UnitTests` en verde; cada método de comportamiento de entidad tiene tests de éxito y de error.
