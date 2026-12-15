import { createFileRoute, useNavigate } from '@tanstack/react-router'
import { PageHeader } from '@/components/page-header'
import { NoteForm } from '@/modules/samples'

export const Route = createFileRoute('/_app/samples/notes/new')({
  component: NewNotePage,
})

function NewNotePage() {
  const navigate = useNavigate()

  return (
    <div className="space-y-6">
      <PageHeader title="Nueva nota" />
      <NoteForm onCreated={() => void navigate({ to: '/samples/notes' })} />
    </div>
  )
}
