---
name: frontend-tests
description: Tests de componentes, hooks y utilidades del frontend con Vitest, Testing Library y MSW usando los mocks que genera Orval. Úsala al escribir o corregir tests en src/Web.
---

# Tests del frontend (Vitest + Testing Library + MSW)

## Cuándo usarla
- Al crear un componente, formulario, hook o utilidad con lógica.
- Al cerrar un feature (skill `slice-compliance`).

## Reglas
1. Archivo junto al código: `project-form.tsx` → `project-form.test.tsx`.
2. Prueba comportamiento visible, no implementación: busca por rol y texto (`getByRole`, `getByLabelText`), nunca por clases CSS.
3. Interacciones con `userEvent` (`const user = userEvent.setup()`), no con `fireEvent`.
4. La API se simula con MSW: el servidor global está en `src/test/server.ts` (`setupServer` de `msw/node`) con `onUnhandledFrame: 'error'` (MSW 3 renombró `onUnhandledRequest`).
5. Usa los handlers generados por Orval (`get<Operation>MockHandler`) y sobrescribe por test con `server.use(...)`.
6. Renderiza con el helper `renderWithProviders` de `src/test/render.tsx` (QueryClient nuevo por test, `retry: false`).
7. Cubre como mínimo: estado de éxito, error de validación 400 mapeado al campo, error 403/500 y estado vacío.
8. Un `describe` por componente, nombres de test en español describiendo el comportamiento.
9. Sin `setTimeout`: espera con `findBy*` o `waitFor`.

## Ejemplo
```tsx
import { http, HttpResponse } from 'msw'
import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { server } from '@/test/server'
import { renderWithProviders } from '@/test/render'
import { ProjectForm } from './project-form'

describe('ProjectForm', () => {
  it('muestra el error del backend en el campo', async () => {
    server.use(
      http.post('*/api/v1/projects', () =>
        HttpResponse.json(
          { status: 400, title: 'Validación', errors: { name: ['Ya existe un proyecto con ese nombre'] } },
          { status: 400 },
        ),
      ),
    )
    const user = userEvent.setup()
    renderWithProviders(<ProjectForm onCreated={vi.fn()} />)

    await user.type(screen.getByLabelText('Nombre'), 'Duplicado')
    await user.click(screen.getByRole('button', { name: 'Guardar' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Ya existe un proyecto con ese nombre')
  })
})
```

## Prohibido
- Llamadas reales a la red o al backend.
- Snapshots de componentes completos.
- Mockear TanStack Query o el router en lugar de usar providers reales.
- Tests que dependan del orden de ejecución.

## Verificación
- `npm run test` en verde.
