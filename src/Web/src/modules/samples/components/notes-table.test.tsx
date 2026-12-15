import { screen, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { renderWithProviders } from '@/test/render'
import { NotesTable } from './notes-table'

describe('NotesTable', () => {
  it('muestra cada nota con su estado', () => {
    renderWithProviders(
      <NotesTable
        notes={[
          {
            id: '1',
            title: 'Procesada ya',
            createdAt: '2026-01-01T12:00:00Z',
            processedAt: '2026-01-01T12:00:01Z',
          },
          {
            id: '2',
            title: 'En cola',
            createdAt: '2026-01-01T12:00:02Z',
            processedAt: null,
          },
        ]}
      />,
    )

    const processedRow = screen.getByRole('row', { name: /Procesada ya/ })
    expect(within(processedRow).getByText('Procesada')).toBeInTheDocument()
    const pendingRow = screen.getByRole('row', { name: /En cola/ })
    expect(within(pendingRow).getByText('Pendiente')).toBeInTheDocument()
  })

  it('muestra un mensaje cuando no hay notas', () => {
    renderWithProviders(<NotesTable notes={[]} />)

    expect(
      screen.getByText('Todavía no hay notas. Crea la primera.'),
    ).toBeInTheDocument()
  })
})
