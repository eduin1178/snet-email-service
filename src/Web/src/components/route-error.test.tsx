import {
  RouterProvider,
  createMemoryHistory,
  createRootRoute,
  createRouter,
} from '@tanstack/react-router'
import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { ApiError } from '@/api/http'
import { renderWithProviders } from '@/test/render'
import { RouteError } from './route-error'

function renderFailingRoute(error: Error) {
  let attempts = 0
  const rootRoute = createRootRoute({
    loader: () => {
      attempts += 1
      if (attempts === 1) throw error
    },
    component: () => <p>Contenido cargado</p>,
    errorComponent: RouteError,
  })
  const router = createRouter({
    routeTree: rootRoute,
    history: createMemoryHistory({ initialEntries: ['/'] }),
  })
  renderWithProviders(<RouterProvider router={router} />)
}

describe('RouteError', () => {
  it('muestra el error y reintenta la carga', async () => {
    renderFailingRoute(new Error('fallo de red'))
    const user = userEvent.setup()

    expect(await screen.findByText('Algo salió mal')).toBeInTheDocument()
    await user.click(screen.getByRole('button', { name: 'Reintentar' }))

    expect(await screen.findByText('Contenido cargado')).toBeInTheDocument()
  })

  it('explica cuando falta permiso', async () => {
    renderFailingRoute(new ApiError(403, { title: 'Prohibido' }))

    expect(
      await screen.findByText('No tienes permiso para ver esta información.'),
    ).toBeInTheDocument()
  })
})
