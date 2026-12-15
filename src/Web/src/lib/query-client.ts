import { QueryClient } from '@tanstack/react-query'
import { ApiError } from '@/api/http'

// Los errores 4xx no se reintentan: no cambiarán repitiendo la petición.
export function createQueryClient() {
  return new QueryClient({
    defaultOptions: {
      queries: {
        staleTime: 30_000,
        retry: (failureCount, error) =>
          !(error instanceof ApiError && error.status < 500) &&
          failureCount < 2,
      },
    },
  })
}
