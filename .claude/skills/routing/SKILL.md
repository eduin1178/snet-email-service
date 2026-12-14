---
name: routing
description: Rutas con TanStack Router basado en archivos - layouts _auth y _app, guardas de sesión y permisos en beforeLoad, search params validados con Zod, loaders con TanStack Query. Úsala al crear o modificar una ruta o pantalla navegable.
---

# Rutas (TanStack Router)

## Cuándo usarla
- Al crear una pantalla nueva o cambiar parámetros, filtros o protección de una ruta.

## Reglas
1. Rutas por archivos en `src/routes/`. `src/routeTree.gen.ts` lo genera el plugin: no lo edites.
2. Layouts: `_auth` (login, consentimiento; sin sesión) y `_app` (autenticado). Toda pantalla privada vive bajo `_app/`.
3. El contexto del router (`createRootRouteWithContext`) contiene `queryClient` y `auth`. `_app` verifica sesión en `beforeLoad` y redirige a `/login` con `redirect`.
4. Cada ruta privada declara su permiso en `beforeLoad` con `requirePermission(context, '<module>.<action>')`, que lanza `redirect` a `/forbidden` si falta.
5. Filtros, paginación, orden y pestañas van en search params validados con un esquema Zod en `validateSearch`, con `.catch()` para valores por defecto.
6. Pasa a `loaderDeps` solo los search params que afectan los datos.
7. El loader precarga con `context.queryClient.ensureQueryData(...)`; el componente lee con `useSuspenseQuery` (ver skill `data-fetching`).
8. Define `pendingComponent` (Skeleton) y `errorComponent` en rutas con datos.
9. Navega con `<Link>` o `useNavigate`; actualiza filtros con `navigate({ search: (prev) => ({ ...prev, page: 1 }) })`.
10. El archivo de ruta es delgado: compone componentes del módulo (skill `frontend-module`).

## Ejemplo
```tsx
// src/routes/_app/projects/index.tsx
import { createFileRoute } from '@tanstack/react-router'
import { useSuspenseQuery } from '@tanstack/react-query'
import { z } from 'zod'
import { getListProjectsQueryOptions } from '@/api/generated/projects'
import { requirePermission } from '@/lib/permissions'
import { ProjectsTable, ProjectsTableSkeleton } from '@/modules/projects'

const searchSchema = z.object({
  q: z.string().optional().catch(undefined),
  page: z.number().int().positive().catch(1),
})

export const Route = createFileRoute('/_app/projects/')({
  validateSearch: searchSchema,
  beforeLoad: ({ context }) => requirePermission(context, 'projects.read'),
  loaderDeps: ({ search: { q, page } }) => ({ q, page }),
  loader: ({ context, deps }) =>
    context.queryClient.ensureQueryData(getListProjectsQueryOptions(deps)),
  pendingComponent: ProjectsTableSkeleton,
  component: ProjectsPage,
})

function ProjectsPage() {
  const deps = Route.useLoaderDeps()
  const { data } = useSuspenseQuery(getListProjectsQueryOptions(deps))
  return <ProjectsTable page={data} />
}
```

## Prohibido
- Rutas privadas fuera de `_app/`.
- Leer `window.location` o `URLSearchParams` a mano.
- Guardar filtros o paginación en `useState` o Zustand (pierden la URL compartible).
- `fetch` directo en loaders o componentes.
- Confiar en la guarda del frontend como seguridad: el backend siempre valida el permiso.
