import { Link } from '@tanstack/react-router'
import { Button } from '@/components/ui/button'
import { StatusPage } from './status-page'

export function NotFoundPage() {
  return (
    <StatusPage
      code="404"
      title="Página no encontrada"
      description="La dirección no existe o fue movida."
    >
      <Button asChild>
        <Link to="/">Volver al inicio</Link>
      </Button>
    </StatusPage>
  )
}
