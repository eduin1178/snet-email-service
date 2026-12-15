import { Link, createFileRoute } from '@tanstack/react-router'
import { PageHeader } from '@/components/page-header'
import { Button } from '@/components/ui/button'

export const Route = createFileRoute('/_app/')({
  component: HomePage,
})

function HomePage() {
  return (
    <div className="space-y-6">
      <PageHeader
        title="Inicio"
        description="Plataforma de envío de email. Las funciones llegan fase a fase."
      />
      <Button asChild variant="outline">
        <Link to="/samples/notes">Ver las notas de ejemplo</Link>
      </Button>
    </div>
  )
}
