import { Link } from '@tanstack/react-router'
import { Button } from '@/components/ui/button'

type Props = {
  cursor: string | undefined
  nextCursor: string | null
}

// Paginación por cursor (keyset): primera página y siguiente. El cursor vive en la URL.
export function NotesPagination({ cursor, nextCursor }: Props) {
  return (
    <nav aria-label="Paginación" className="flex justify-end gap-2">
      <Button variant="outline" size="sm" disabled={!cursor} asChild={!!cursor}>
        {cursor ? (
          <Link to="/samples/notes" search={{}}>
            Primera página
          </Link>
        ) : (
          <span>Primera página</span>
        )}
      </Button>
      <Button
        variant="outline"
        size="sm"
        disabled={!nextCursor}
        asChild={!!nextCursor}
      >
        {nextCursor ? (
          <Link to="/samples/notes" search={{ cursor: nextCursor }}>
            Siguiente
          </Link>
        ) : (
          <span>Siguiente</span>
        )}
      </Button>
    </nav>
  )
}
