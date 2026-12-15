import { Link } from '@tanstack/react-router'
import { Button } from '@/components/ui/button'
import { StatusPage } from './status-page'

export function ForbiddenPage() {
  return (
    <StatusPage
      code="403"
      title="No tienes permiso"
      description="Tu rol no permite ver esta página. Si crees que es un error, pide acceso a un administrador."
    >
      <Button asChild>
        <Link to="/">Volver al inicio</Link>
      </Button>
    </StatusPage>
  )
}
