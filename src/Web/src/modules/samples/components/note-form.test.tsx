import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it, vi } from 'vitest'
import { getCreateNoteMockHandler } from '@/api/generated/samples/samples.msw'
import { Toaster } from '@/components/ui/sonner'
import { renderWithProviders } from '@/test/render'
import { server } from '@/test/server'
import { NoteForm } from './note-form'

const notesUrl = '*/api/v1/samples/notes'

function renderForm() {
  const onCreated = vi.fn()
  renderWithProviders(
    <>
      <NoteForm onCreated={onCreated} />
      <Toaster />
    </>,
  )
  return { onCreated, user: userEvent.setup() }
}

describe('NoteForm', () => {
  it('crea la nota y avisa con su id', async () => {
    server.use(
      getCreateNoteMockHandler({
        id: '01a27706-8e3f-79dc-a122-aa30cf2bd456',
        title: 'Mi nota',
        createdAt: '2026-01-01T12:00:00Z',
      }),
    )
    const { onCreated, user } = renderForm()

    await user.type(screen.getByLabelText('Título'), 'Mi nota')
    await user.click(screen.getByRole('button', { name: 'Guardar' }))

    await vi.waitFor(() =>
      expect(onCreated).toHaveBeenCalledWith(
        '01a27706-8e3f-79dc-a122-aa30cf2bd456',
      ),
    )
    expect(await screen.findByText('Nota creada')).toBeInTheDocument()
  })

  it('valida el título antes de enviar', async () => {
    const { onCreated, user } = renderForm()

    await user.type(screen.getByLabelText('Título'), 'a')
    await user.clear(screen.getByLabelText('Título'))

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'El título es obligatorio.',
    )
    expect(onCreated).not.toHaveBeenCalled()
  })

  it('muestra en el campo el error de validación del backend', async () => {
    server.use(
      http.post(notesUrl, () =>
        HttpResponse.json(
          {
            status: 400,
            title: 'La solicitud tiene datos inválidos.',
            errors: { title: ['El título ya existe.'] },
          },
          { status: 400 },
        ),
      ),
    )
    const { onCreated, user } = renderForm()

    await user.type(screen.getByLabelText('Título'), 'Repetida')
    await user.click(screen.getByRole('button', { name: 'Guardar' }))

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'El título ya existe.',
    )
    expect(onCreated).not.toHaveBeenCalled()
  })

  it('avisa cuando el servidor falla', async () => {
    server.use(
      http.post(notesUrl, () =>
        HttpResponse.json(
          { status: 500, title: 'Ocurrió un error inesperado.' },
          { status: 500 },
        ),
      ),
    )
    const { onCreated, user } = renderForm()

    await user.type(screen.getByLabelText('Título'), 'Falla')
    await user.click(screen.getByRole('button', { name: 'Guardar' }))

    expect(
      await screen.findByText('Ocurrió un error inesperado.'),
    ).toBeInTheDocument()
    expect(onCreated).not.toHaveBeenCalled()
  })
})
