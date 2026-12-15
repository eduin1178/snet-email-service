import type { ReactNode } from 'react'

type Props = {
  code: string
  title: string
  description: string
  children?: ReactNode
}

// Página de estado (404, 403, error) con un mensaje y acciones.
export function StatusPage({ code, title, description, children }: Props) {
  return (
    <section className="mx-auto flex max-w-md flex-col items-center gap-4 py-16 text-center">
      <p className="text-muted-foreground text-sm font-medium">{code}</p>
      <h1 className="text-2xl font-semibold tracking-tight">{title}</h1>
      <p className="text-muted-foreground">{description}</p>
      {children && <div className="flex gap-2">{children}</div>}
    </section>
  )
}
