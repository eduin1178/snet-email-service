import { Skeleton } from '@/components/ui/skeleton'

// Estado de carga por defecto de las rutas (pendingComponent).
export function PageSkeleton() {
  return (
    <div className="space-y-4" aria-busy="true" aria-label="Cargando">
      <Skeleton className="h-8 w-48" />
      <Skeleton className="h-4 w-80" />
      <Skeleton className="h-40 w-full" />
    </div>
  )
}
