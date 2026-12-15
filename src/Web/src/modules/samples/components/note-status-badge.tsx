import { Badge } from '@/components/ui/badge'

export function NoteStatusBadge({
  processedAt,
}: {
  processedAt: string | null
}) {
  return processedAt ? (
    <Badge>Procesada</Badge>
  ) : (
    <Badge variant="outline">Pendiente</Badge>
  )
}
