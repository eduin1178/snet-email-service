---
name: slice-compliance
description: Verificación de cumplimiento de un slice completo (validación, permisos, multi-tenant, auditoría, errores, arquitectura, API, MCP, tests, frontend y cierre) con reporte ✅/❌ por ítem, terminando con security-audit. Úsala al cerrar cualquier feature o antes de abrir un PR.
---

# Verificación de cumplimiento del slice

## Cuándo usarla
- Al terminar un feature (último paso de `feature-workflow`).
- Antes de abrir o aprobar un PR que toque casos de uso.

## Reglas
1. Identifica los archivos del slice: `git diff --name-only main...HEAD` (o los archivos del caso de uso indicado).
2. Revisa **cada** ítem de la tabla con la verificación indicada. No marques ✅ sin evidencia (archivo:línea o salida de comando).
3. Los ítems 🔒 son además tests automáticos (`architecture-tests`, `backend-integration-tests`); verifícalos corriendo esos tests, no solo leyendo código.
4. Un ítem que no aplica se marca `N/A` con el motivo (ej. "sin body" para validación).
5. Si hay algún ❌, corrígelo (o propón la corrección) y repite la verificación de ese ítem.
6. Termina siempre invocando `security-audit` en modo feature sobre los mismos archivos.

## Checklist
| # | Área | Verificación | Cómo verificar |
|---|---|---|---|
| 1 | Validación | Cada `Request` con body tiene `Validator` y el endpoint `.WithValidation<Request>()` | Grep `class Validator` y `WithValidation` en el archivo del slice (`validation`) |
| 2 | Permisos 🔒 | Todo endpoint `.RequirePermission(<Module>Permissions.X)` o `.AllowAnonymous()`; toda tool `[Authorize(Policy = ...)]`; permiso nuevo asignado en `RolePermissions` | Grep en el slice y `RolePermissions`; `dotnet test tests/ArchitectureTests` (`authorization`) |
| 3 | Multi-tenant 🔒 | Entidad de tenant implementa `ITenantOwned`; sin `tenantId` en el Request; sin `IgnoreQueryFilters()`; test 404 de otro tenant | Grep `ITenantOwned`, `IgnoreQueryFilters`, `TenantId` en Request; test de aislamiento existe y pasa (`multitenancy`) |
| 4 | Auditoría | Acción de negocio con `RecordBusiness("<module>.<entity>.<verbo>", ...)`; eventos de seguridad con `RecordSecurity`; sin datos sensibles en `data`; 🔒 entidad `IAuditable` cubierta por el interceptor | Grep `RecordBusiness`/`RecordSecurity`; test de integración consulta la auditoría (`auditing`) |
| 5 | Errores | El handler devuelve `Result`/`Result<T>` con errores de `<Entity>Errors`; endpoint usa `ToHttpResult`; sin `throw` para negocio | Grep `throw new` y `ToHttpResult` en el slice (`use-cases`) |
| 6 | Arquitectura 🔒 | Sin uso de internals de otro módulo (solo `Contracts`); Api/Worker sin lógica; un solo `SaveChangesAsync` por handler | `dotnet test tests/ArchitectureTests`; contar `SaveChangesAsync` en el handler (`module-structure`) |
| 7 | API | `.WithName(nameof(UseCase))` y `.WithSummary(...)`; `TypedResults`; `{id:guid}`; `CancellationToken` propagado; `Idempotency-Key` y rate limit en endpoints públicos con efectos | Leer `Map` del slice; grep `CancellationToken` en llamadas async (`endpoints`) |
| 8 | MCP | Si aplica: tool en `Modules/<M>/Mcp/` que llama al mismo `Handler`, anotaciones (`ReadOnly`/`Destructive`), scope correcto, confirmación MRTR en destructivas; test con `McpClient` | Leer `<Module>Tools.cs`; test de integración MCP (`mcp-server` y, si existe, la skill de catálogo MCP del dominio) |
| 9 | Tests backend | Unit tests de reglas de la entidad y del validador; integración con matriz 2xx/400/403/404 + efecto en BD + auditoría | Listar tests del slice; `dotnet test` (`backend-unit-tests`, `backend-integration-tests`) |
| 10 | Frontend | Ruta bajo `_app` con `requirePermission`; cliente regenerado (`npm run api:generate` sin diff pendiente); formulario con Zod y mapeo de 400 a campos; acciones con `<Can>`/`usePermission`; estados cargando/vacío/error | `git status src/Web/src/api/generated`; leer ruta y componentes (`routing`, `forms`, `ui-design`) |
| 11 | Tests frontend | Tests Vitest de componentes con lógica (éxito, 400, error, vacío); E2E si es flujo crítico | `npm run test` (`frontend-tests`, `e2e-tests`) |
| 12 | Cierre | Build sin warnings, todos los tests en verde, lint y formato | Ver bloque de comandos |

## Comandos de cierre
```bash
dotnet build            # 0 warnings, 0 errores
dotnet test             # todo en verde (incluye ArchitectureTests e IntegrationTests)
cd src/Web
npm run api:generate && git diff --exit-code src/api/generated
npm run typecheck && npm run lint && npm run format:check && npm run test
```

## Ejemplo de reporte
```
Slice: Projects/ArchiveProject
| # | Área          | Estado | Evidencia |
| 1 | Validación    | ✅ | ArchiveProject.cs:12 Validator; :41 WithValidation |
| 2 | Permisos      | ✅ | ArchiveProject.cs:44 RequirePermission(ProjectsPermissions.Archive); RolePermissions.cs:31 |
| 3 | Multi-tenant  | ✅ | Project : ITenantOwned; ArchiveProjectTests.Archive_FromOtherTenant_ReturnsNotFound pasa |
| 4 | Auditoría     | ❌ | Falta RecordBusiness en Handler → agregar "projects.project.archived" |
| 8 | MCP           | N/A | El caso de uso no está en el catálogo MCP |
...
Resultado: 1 ❌ → corregido y re-verificado → todo ✅
security-audit: 0 hallazgos
```

## Prohibido
- Marcar ✅ sin evidencia concreta.
- Omitir ítems o declarar el feature terminado con ❌.
- Desactivar o saltar tests para pasar el checklist.
- Cerrar sin ejecutar `security-audit`.
