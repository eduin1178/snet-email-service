---
name: forms
description: Formularios con TanStack Form + Zod, componentes de shadcn/ui y mapeo de errores de validación del backend (ProblemDetails) a errores de campo. Úsala al crear o modificar cualquier formulario.
---

# Formularios (TanStack Form + Zod)

## Cuándo usarla
- Al crear o modificar un formulario de creación, edición o filtros complejos.

## Reglas
1. Usa `useForm` de `@tanstack/react-form` con `defaultValues` tipados y el esquema Zod en `validators.onChange` (o `onBlur`).
2. Reutiliza el esquema Zod generado por Orval para el request cuando exista; si necesitas mensajes en español o reglas de UI, extiéndelo en `src/modules/<module>/schemas.ts`.
3. La validación del frontend es de forma (requeridos, longitudes, formatos). Las reglas de negocio las valida el backend.
4. Envía con la mutación generada dentro de `validators.onSubmitAsync`; si falla con `ApiError` 400, devuelve `{ form, fields }` con `toFieldErrors(error)` para mostrar los errores del backend en cada campo.
5. Cada campo usa `<form.Field name="...">` con `<Label htmlFor>`, el input de shadcn y el error en `role="alert"`.
6. El botón de envío se deshabilita con `form.Subscribe` (`canSubmit`, `isSubmitting`).
7. Tras éxito: `toast.success`, invalidación (skill `data-fetching`) y navegación.
8. Los nombres de campo coinciden con las propiedades del request en camelCase, para que los errores del backend se mapeen sin traducción.

## Ejemplo
```tsx
import { useForm } from '@tanstack/react-form'
import { z } from 'zod'
import { useCreateProject } from '@/api/generated/projects'
import { ApiError, toFieldErrors } from '@/api/http'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'

const schema = z.object({ name: z.string().min(3, 'Mínimo 3 caracteres').max(100) })

export function ProjectForm({ onCreated }: { onCreated: (id: string) => void }) {
  const createProject = useCreateProject()
  const form = useForm({
    defaultValues: { name: '' },
    validators: {
      onChange: schema,
      onSubmitAsync: async ({ value }) => {
        try {
          const created = await createProject.mutateAsync({ data: value })
          onCreated(created.id)
          return null
        } catch (error) {
          if (error instanceof ApiError && error.status === 400) return toFieldErrors(error)
          throw error
        }
      },
    },
  })
  return (
    <form onSubmit={(e) => { e.preventDefault(); void form.handleSubmit() }}>
      <form.Field name="name">
        {(field) => (
          <div className="grid gap-2">
            <Label htmlFor={field.name}>Nombre</Label>
            <Input id={field.name} value={field.state.value} onBlur={field.handleBlur}
              onChange={(e) => field.handleChange(e.target.value)} />
            {!field.state.meta.isValid && (
              <p role="alert" className="text-destructive text-sm">{field.state.meta.errors.map((e) => e?.message).join(', ')}</p>
            )}
          </div>
        )}
      </form.Field>
      <form.Subscribe selector={(s) => [s.canSubmit, s.isSubmitting] as const}>
        {([canSubmit, isSubmitting]) => <Button type="submit" disabled={!canSubmit}>{isSubmitting ? 'Guardando…' : 'Guardar'}</Button>}
      </form.Subscribe>
    </form>
  )
}
```

## Prohibido
- `useState` por campo o formularios no controlados con `FormData`.
- React Hook Form u otras librerías de formularios.
- Ignorar los errores 400 del backend o mostrarlos solo como toast genérico.
- Duplicar en el frontend reglas de negocio del backend.
