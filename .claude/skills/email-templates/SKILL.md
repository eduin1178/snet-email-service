---
name: email-templates
description: Plantillas de email en Liquid (Fluid) ejecutadas en sandbox, con validación al guardar, versionado, caché del template parseado, vista previa renderizada en backend y editor CodeMirror en el frontend. Úsala al crear o cambiar cualquier cosa relacionada con plantillas, su renderizado o su editor.
---

# Plantillas de email (Fluid / Liquid)

## Cuándo usarla
- Al crear, editar, publicar o renderizar plantillas.
- Al tocar el renderizador (`ITemplatesApi.RenderAsync`) o la vista previa.
- Al trabajar en el editor de plantillas del frontend.

## Reglas
1. Una `Template` tiene `TemplateVersion`s inmutables (asunto, HTML, texto). Editar crea una versión borrador; publicar la congela. Las campañas referencian una **versión**, nunca la plantilla.
2. Parsea y valida al guardar (`FluidParser.TryParse`). Error de sintaxis → `Result` con `ErrorType.Validation` indicando línea y columna.
3. Renderiza **solo** con las `TemplateOptions` compartidas del sandbox (`TemplateRenderer` en el módulo Templates):
   - `MemberAccessStrategy` por defecto (nada registrado) + `ConfigureMemberAccess` solo con los modelos permitidos.
   - Límites: `WithMaxRecursion`, `WithMaxSteps`, `WithMaxOutputSize`, `WithMaxCollectionSize`.
   - Sin file provider (sin `include`/`render` de archivos).
   - `CancellationToken` con timeout por render.
4. El modelo de render es un DTO plano y explícito (`contact`, `tenant`, `unsubscribe_url`, `custom`), nunca una entidad de EF.
5. Variables permitidas documentadas en `TemplateVariables` y validadas al publicar (variable desconocida → advertencia en vista previa, error al publicar).
6. Cachea el `IFluidTemplate` parseado por `TemplateVersionId` con HybridCache (ver `caching`). Las versiones publicadas son inmutables, así que la clave no expira por cambios.
7. Crea un `TemplateContext` nuevo por render (no es thread-safe).
8. La vista previa la renderiza el backend con datos de ejemplo. El frontend la muestra en `<iframe sandbox="" srcDoc=...>` (sin `allow-scripts`).
9. Editor: CodeMirror con lenguaje HTML/Liquid (`@codemirror/lang-liquid`) dentro de `src/modules/templates/components/` (ver `ui-design`, `forms`).
10. Audita `templates.template.published` y `templates.template.deleted` (ver `auditing`).

## Ejemplo
```csharp
internal sealed class TemplateRenderer(HybridCache cache)
{
    private static readonly FluidParser Parser = new();
    private static readonly TemplateOptions Options = new TemplateOptionsBuilder()
        .WithMaxRecursion(20)
        .WithMaxSteps(10_000)
        .WithMaxOutputSize(1_000_000)
        .WithMaxCollectionSize(10_000)
        .ConfigureMemberAccess(s => s.Register<RenderModel.ContactModel>("first_name", c => c.FirstName))
        .Build();

    public async Task<Result<string>> RenderAsync(Guid versionId, string source, RenderModel model, CancellationToken ct)
    {
        if (!Parser.TryParse(source, out var template, out var error))
            return TemplateErrors.Syntax(error);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(2));
        var context = new TemplateContext(model, Options) { CancellationToken = timeout.Token };
        return await template.RenderAsync(context);
    }
}
```
(En el código real, el `IFluidTemplate` parseado se obtiene de HybridCache por `versionId`.)

## Prohibido
- Razor u otro motor para plantillas de usuario.
- Registrar tipos completos o usar `UnsafeMemberAccessStrategy`.
- Pasar entidades de EF o servicios al `TemplateContext`.
- Renderizar la vista previa en el navegador o en un iframe con `allow-scripts`/`allow-same-origin`.
- Modificar una `TemplateVersion` publicada.

## Verificación
- Test: plantilla con sintaxis inválida → 400 con línea y columna.
- Test: bucle infinito o salida gigante → falla controlada por límites/timeout, no cuelga el Worker.
- Test: acceso a un miembro no registrado no devuelve datos.
- La vista previa usa iframe con `sandbox` vacío.
