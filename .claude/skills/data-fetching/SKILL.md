---
name: data-fetching
description: Consumo de la API con el cliente que genera Orval y TanStack Query - regenerar el cliente, queryOptions en loaders, useSuspenseQuery, mutaciones e invalidación, manejo de ApiError. Úsala siempre que el frontend lea o escriba datos del backend.
---

# Datos del servidor (Orval + TanStack Query)

## Cuándo usarla
- Al leer o modificar datos de la API desde el frontend.
- Después de cambiar endpoints en el backend.

## Reglas
1. El contrato viene del OpenAPI del backend: tras cambiar endpoints ejecuta `dotnet build` y luego `npm run api:generate`. Nunca escribas tipos ni `fetch` de la API a mano.
2. `src/api/generated/` es solo lectura. Todo request pasa por el mutator `src/api/http.ts` (`credentials: 'include'`, parsea ProblemDetails y lanza `ApiError`).
3. Lecturas: en el loader `queryClient.ensureQueryData(getXQueryOptions(params))`; en el componente `useSuspenseQuery(getXQueryOptions(params))` con los mismos parámetros.
4. Fuera de rutas (componentes secundarios, polling) usa el hook generado `useX(params)` y maneja `isPending`/`isError`.
5. Escrituras con el hook de mutación generado (`useCreateX`, `useUpdateX`...). En `onSuccess` invalida con la query key generada (`getListXQueryKey()`) y muestra `toast`.
6. Invalida lo mínimo necesario: la lista afectada y el detalle modificado.
7. Errores: `ApiError` expone `status`, `title`, `detail` y `errors` (validación). Los 400 se mapean al formulario (skill `forms`); el resto se muestra como `toast.error(error.detail ?? error.title)`.
8. 401 redirige a login (lo hace el mutator); 403 muestra "No tienes permiso".
9. Actualizaciones en tiempo real: los eventos de SignalR actualizan la caché con `setQueryData` o invalidan (ver `src/lib/realtime`).
10. No guardes datos del servidor en Zustand ni en `useState`.

## Ejemplo
```tsx
// src/modules/projects/hooks/use-archive-project.ts
import { useQueryClient } from '@tanstack/react-query'
import { toast } from 'sonner'
import {
  getGetProjectQueryKey,
  getListProjectsQueryKey,
  useArchiveProject as useArchiveProjectMutation,
} from '@/api/generated/projects'
import { ApiError } from '@/api/http'

export function useArchiveProject() {
  const queryClient = useQueryClient()
  return useArchiveProjectMutation({
    mutation: {
      onSuccess: async (_data, { projectId }) => {
        await Promise.all([
          queryClient.invalidateQueries({ queryKey: getListProjectsQueryKey() }),
          queryClient.invalidateQueries({ queryKey: getGetProjectQueryKey(projectId) }),
        ])
        toast.success('Proyecto archivado')
      },
      onError: (error) => {
        if (error instanceof ApiError) toast.error(error.detail ?? error.title)
      },
    },
  })
}
```

## Prohibido
- `fetch`/`axios` directos a `/api`.
- Editar `src/api/generated/` o copiar tipos generados a otros archivos.
- `queryClient.invalidateQueries()` sin `queryKey` (invalida todo).
- Query keys escritas a mano para endpoints generados.

## Verificación
- `npm run api:generate && npm run typecheck` sin errores tras cambios en la API.
