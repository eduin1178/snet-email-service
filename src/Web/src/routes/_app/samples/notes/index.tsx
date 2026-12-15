import { useSuspenseQuery } from '@tanstack/react-query'
import { Link, createFileRoute } from '@tanstack/react-router'
import { Plus } from 'lucide-react'
import { PageHeader } from '@/components/page-header'
import { Button } from '@/components/ui/button'
import {
  NotesPagination,
  NotesTable,
  notesQueryOptions,
  notesSearchSchema,
} from '@/modules/samples'

export const Route = createFileRoute('/_app/samples/notes/')({
  validateSearch: notesSearchSchema,
  loaderDeps: ({ search: { cursor } }) => ({ cursor }),
  loader: ({ context, deps }) =>
    context.queryClient.ensureQueryData(notesQueryOptions(deps)),
  component: NotesPage,
})

function NotesPage() {
  const deps = Route.useLoaderDeps()
  const { data } = useSuspenseQuery(notesQueryOptions(deps))

  return (
    <div className="space-y-6">
      <PageHeader
        title="Notas de ejemplo"
        description="Cada nota viaja de la API al Worker por la cola de mensajes; el Worker la marca como procesada."
        actions={
          <Button asChild>
            <Link to="/samples/notes/new">
              <Plus aria-hidden />
              Nueva nota
            </Link>
          </Button>
        }
      />
      <NotesTable notes={data.items} />
      <NotesPagination cursor={deps.cursor} nextCursor={data.nextCursor} />
    </div>
  )
}
