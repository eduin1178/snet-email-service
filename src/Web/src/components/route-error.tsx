import { useQueryErrorResetBoundary } from '@tanstack/react-query'
import { useRouter, type ErrorComponentProps } from '@tanstack/react-router'
import { useEffect } from 'react'
import { ApiError } from '@/api/http'
import { Button } from '@/components/ui/button'
import { StatusPage } from './status-page'

// Error por defecto de las rutas: mensaje claro y "Reintentar", que vuelve a cargar la ruta y sus consultas.
export function RouteError({ error }: ErrorComponentProps) {
  const router = useRouter()
  const queryErrorResetBoundary = useQueryErrorResetBoundary()

  useEffect(() => {
    queryErrorResetBoundary.reset()
  }, [queryErrorResetBoundary])

  const description =
    error instanceof ApiError && error.status === 403
      ? 'No tienes permiso para ver esta información.'
      : 'No pudimos cargar la información. Intenta de nuevo en unos segundos.'

  return (
    <StatusPage code="Error" title="Algo salió mal" description={description}>
      <Button onClick={() => void router.invalidate()}>Reintentar</Button>
    </StatusPage>
  )
}
