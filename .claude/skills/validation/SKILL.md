---
name: validation
description: Validación de requests con FluentValidation y el filtro WithValidation (400 ValidationProblem). Úsala al crear o cambiar un Request de un caso de uso o un mensaje de entrada.
---

# Validación de entrada

## Cuándo usarla
- Todo `Request` con datos de entrada (body, query o ruta compleja).
- Diferenciar validación de entrada vs. regla de negocio.

## Reglas
1. Un `internal sealed class Validator : AbstractValidator<Request>` dentro del archivo del caso de uso.
2. El endpoint aplica `.WithValidation<Request>()`; si falla responde 400 `ValidationProblem` con errores por campo (el frontend los mapea a cada input).
3. Los validadores se registran por assembly en `Core` (`AddValidatorsFromAssembly`, `includeInternalTypes: true`).
4. Validación de **forma**: requerido, longitudes, formatos, rangos, enums válidos. Mensajes en español.
5. Reglas de **negocio** (estado, unicidad, existencia, permisos sobre el recurso) van en entidad/handler y devuelven `Result` (409/404/403), no en el validador.
6. Longitudes máximas iguales a las configuradas en EF Core (constantes compartidas en la entidad: `Project.NameMaxLength`).
7. Nombres de propiedad en camelCase en la respuesta (coinciden con el JSON).
8. Validadores sin acceso a BD. Si necesitas consultar, es regla de negocio.

## Ejemplo
```csharp
internal sealed class Validator : AbstractValidator<Request>
{
    public Validator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(Project.NameMaxLength);
        RuleFor(x => x.DueDate)
            .GreaterThan(x => x.StartDate).When(x => x.DueDate is not null)
            .WithMessage("La fecha límite debe ser posterior al inicio.");
    }
}
```

## Prohibido
- `[Required]`/DataAnnotations en Requests.
- Validar a mano dentro del handler con `if` lo que puede ser una regla del validador.
- `MustAsync` con consultas a BD.
- Lanzar `ValidationException`.

## Verificación
- Cada Request con datos tiene `Validator` y el endpoint usa `.WithValidation<Request>()`.
- Test de integración que envía un request inválido y recibe 400 con el campo esperado.
