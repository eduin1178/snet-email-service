import { useForm } from '@tanstack/react-form'
import { toast } from 'sonner'
import { ApiError, toFieldErrors } from '@/api/http'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { useCreateNote } from '../hooks/use-create-note'
import { noteFormSchema, type NoteFormValues } from '../schemas'

type Props = {
  onCreated: (id: string) => void
}

const defaultValues: NoteFormValues = { title: '' }

export function NoteForm({ onCreated }: Props) {
  const createNote = useCreateNote()

  const form = useForm({
    defaultValues,
    validators: {
      onChange: noteFormSchema,
      onSubmitAsync: async ({ value }) => {
        try {
          const created = await createNote.mutateAsync({ data: value })
          onCreated(created.id)
          return null
        } catch (error) {
          if (error instanceof ApiError && error.status === 400) {
            return toFieldErrors(error)
          }
          toast.error(
            error instanceof ApiError
              ? (error.detail ?? error.title)
              : 'No pudimos crear la nota.',
          )
          return null
        }
      },
    },
  })

  return (
    <form
      noValidate
      className="grid max-w-lg gap-6"
      onSubmit={(event) => {
        event.preventDefault()
        void form.handleSubmit()
      }}
    >
      <form.Field name="title">
        {(field) => (
          <div className="grid gap-2">
            <Label htmlFor={field.name}>Título</Label>
            <Input
              id={field.name}
              name={field.name}
              value={field.state.value}
              aria-invalid={!field.state.meta.isValid}
              onBlur={field.handleBlur}
              onChange={(event) => field.handleChange(event.target.value)}
            />
            {!field.state.meta.isValid && (
              <p role="alert" className="text-destructive text-sm">
                {field.state.meta.errors
                  .map((error) =>
                    typeof error === 'string' ? error : error?.message,
                  )
                  .join(', ')}
              </p>
            )}
          </div>
        )}
      </form.Field>
      <form.Subscribe
        selector={(state) => [state.canSubmit, state.isSubmitting] as const}
      >
        {([canSubmit, isSubmitting]) => (
          <div>
            <Button type="submit" disabled={!canSubmit || isSubmitting}>
              {isSubmitting ? 'Guardando…' : 'Guardar'}
            </Button>
          </div>
        )}
      </form.Subscribe>
    </form>
  )
}
