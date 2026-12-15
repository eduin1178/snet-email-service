import { getListNotesSuspenseQueryOptions } from '@/api/generated/samples/samples'
import type { NotesSearch } from '../schemas'

export const NOTES_PAGE_SIZE = 20

// Mientras haya notas pendientes, la consulta se refresca cada segundo para mostrar cuándo el Worker las procesa.
export function notesQueryOptions({ cursor }: NotesSearch) {
  return getListNotesSuspenseQueryOptions(
    { cursor, pageSize: NOTES_PAGE_SIZE },
    {
      query: {
        refetchInterval: (query) =>
          query.state.data?.items.some((note) => note.processedAt === null)
            ? 1000
            : false,
      },
    },
  )
}
