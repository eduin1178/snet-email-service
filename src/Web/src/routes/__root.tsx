import { Link, Outlet, createRootRoute } from '@tanstack/react-router'
import { TanStackRouterDevtools } from '@tanstack/react-router-devtools'

export const Route = createRootRoute({
  component: RootLayout,
  notFoundComponent: () => (
    <p className="text-slate-600">Página no encontrada.</p>
  ),
})

const linkClass =
  'rounded-md px-3 py-2 text-sm font-medium text-slate-600 hover:bg-slate-100 hover:text-slate-900'

function RootLayout() {
  return (
    <div className="min-h-screen bg-slate-50 text-slate-900">
      <header className="border-b border-slate-200 bg-white">
        <nav className="mx-auto flex max-w-5xl items-center gap-2 px-4 py-3">
          <span className="mr-4 text-lg font-semibold">Email</span>
          <Link
            to="/"
            className={linkClass}
            activeProps={{ className: 'bg-slate-100 text-slate-900' }}
            activeOptions={{ exact: true }}
          >
            Inicio
          </Link>
          <Link
            to="/weather"
            className={linkClass}
            activeProps={{ className: 'bg-slate-100 text-slate-900' }}
          >
            Clima
          </Link>
        </nav>
      </header>
      <main className="mx-auto max-w-5xl px-4 py-8">
        <Outlet />
      </main>
      <TanStackRouterDevtools position="bottom-right" />
    </div>
  )
}
