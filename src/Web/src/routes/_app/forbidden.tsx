import { createFileRoute } from '@tanstack/react-router'
import { ForbiddenPage } from '@/components/forbidden-page'

// Destino de requirePermission cuando falta un permiso (F1).
export const Route = createFileRoute('/_app/forbidden')({
  component: ForbiddenPage,
})
