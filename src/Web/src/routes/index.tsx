import { Link, createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/')({
  component: HomePage,
})

function HomePage() {
  return (
    <section className="space-y-4">
      <h1 className="text-3xl font-bold tracking-tight">Bienvenido</h1>
      <p className="text-slate-600">
        ASP.NET Core + React + TypeScript, con TanStack Router, Tailwind CSS y
        Aspire.
      </p>
      <Link
        to="/weather"
        className="inline-block rounded-md bg-slate-900 px-4 py-2 text-sm font-medium text-white hover:bg-slate-700"
      >
        Ver pronóstico desde la API
      </Link>
    </section>
  )
}
