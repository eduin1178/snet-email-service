import { createFileRoute } from '@tanstack/react-router'

export const Route = createFileRoute('/')({
  component: HomePage,
})

function HomePage() {
  return (
    <section className="space-y-4">
      <h1 className="text-3xl font-bold tracking-tight">Bienvenido</h1>
      <p className="text-muted-foreground">
        ASP.NET Core + React + TypeScript, con TanStack Router, Tailwind CSS y
        Aspire.
      </p>
    </section>
  )
}
