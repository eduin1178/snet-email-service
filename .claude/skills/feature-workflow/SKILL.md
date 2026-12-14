---
name: feature-workflow
description: Orden obligatorio para construir un feature de punta a punta (contrato y entidad, caso de uso con validación, permisos y auditoría, endpoint, tool MCP, tests, cliente generado, pantalla, verificación). Úsala al iniciar cualquier feature o caso de uso nuevo, backend o full-stack.
---

# Flujo para construir un feature

## Cuándo usarla
- Al empezar un caso de uso nuevo o un cambio que cruce backend y frontend.
- Cuando no sepas qué sigue en un feature a medio hacer.

## Reglas
1. Sigue los pasos **en orden**. No pases al siguiente si el anterior no compila o sus tests fallan.
2. Antes de cada paso, carga la skill indicada y aplica sus reglas.
3. Un feature = un caso de uso (un archivo de slice) + su pantalla. Si el pedido incluye varios, repite el flujo por cada uno.
4. No declares el feature terminado sin un reporte de `slice-compliance` todo en ✅.

## Pasos
| # | Paso | Skill |
|---|---|---|
| 1 | Ubicar el módulo; si no existe, crearlo (carpetas, `IModule`, `Contracts/`) | `module-structure` |
| 2 | Contrato público: permisos en `<Module>Permissions`, eventos de integración e `I<Module>Api` si otro módulo lo necesita | `module-structure`, `authorization` |
| 3 | Entidad e invariantes con `Result`, errores en `<Entity>Errors`, `ITenantOwned`/`IAuditable` | `domain-entities`, `multitenancy` |
| 4 | Configuración EF y migración (particionada si es de alto volumen) | `persistence`, `migrations` |
| 5 | Caso de uso: `Request`, `Response`, `Validator`, `Handler` (cargar → entidad → `RecordBusiness` → un `SaveChangesAsync`) | `use-cases`, `validation`, `auditing` |
| 6 | Efectos secundarios con eventos de dominio / integración; trabajo pesado en el Worker | `domain-events`, `background-messaging` |
| 7 | Endpoint en `Map`: `.WithName`, `.WithSummary`, `.WithValidation<Request>()`, `.RequirePermission(...)` | `endpoints` |
| 8 | Tool MCP si el caso de uso aplica para agentes (mismo Handler, scope, confirmación MRTR si es destructiva) | `mcp-server` |
| 9 | Tests unitarios de la entidad y validador; integración con la matriz 2xx/400/403/404 + auditoría | `backend-unit-tests`, `backend-integration-tests` |
| 10 | `dotnet build` (0 warnings) y `dotnet test` | — |
| 11 | Regenerar el cliente: `npm run api:generate` (en `src/Web`) | `data-fetching` |
| 12 | Frontend: módulo, ruta protegida, datos, formulario, tabla, estados vacío/error | `frontend-module`, `routing`, `data-fetching`, `forms`, `data-tables`, `ui-design` |
| 13 | Tiempo real si el feature muestra progreso o cambios en vivo | `realtime` |
| 14 | Tests frontend; E2E si es un flujo crítico | `frontend-tests`, `e2e-tests` |
| 15 | Verificación final del slice y seguridad | `slice-compliance` (invoca `security-audit`) |

## Ejemplo
Pedido: "permitir archivar proyectos".
```
1-2  Projects ya existe → agregar ProjectsPermissions.Archive y asignarlo a Admin en RolePermissions
3    Project.Archive(DateTimeOffset now) → Result (ProjectErrors.AlreadyArchived)
5    Modules/Projects/ArchiveProject.cs (Request, Validator, Handler con RecordBusiness)
7    POST /api/v1/projects/{id:guid}/archive → .RequirePermission(ProjectsPermissions.Archive)
8    archive_project (Destructive = true, confirmación MRTR, scope mcp:write)
9    ProjectTests.Archive_*, ArchiveProjectTests (204, 403 viewer, 404 otro tenant, auditoría)
11   npm run api:generate → useArchiveProject
12   botón "Archivar" con <Can permission="projects.archive"> + diálogo de confirmación
15   slice-compliance → reporte ✅
```

## Prohibido
- Empezar por el frontend con tipos inventados antes de que exista el endpoint.
- Saltar tests "para después".
- Cerrar el feature con warnings, tests en rojo o ítems ❌ en `slice-compliance`.
