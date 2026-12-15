---
name: ui-design
description: Reglas de diseño de interfaz con shadcn/ui, Tailwind 4, tema claro/oscuro, layout, íconos, toasts, formatos es-CO y accesibilidad. Úsala al crear o modificar cualquier componente visual o pantalla del frontend.
---

# Diseño de UI

## Cuándo usarla
- Al crear o cambiar componentes, pantallas, estilos o layout en `src/Web`.
- Al agregar un componente de shadcn/ui.

## Reglas
1. Usa primero un componente de `src/components/ui/` (shadcn). Si no existe, agrégalo con `npx shadcn@latest add <componente>`; nunca lo copies a mano de otra fuente.
2. Los componentes de `src/components/ui/` son código propio: ajústalos ahí; no los envuelvas para "parchar" estilos.
3. Componentes compartidos de la app en `src/components/`; los de un módulo en `src/modules/<module>/components/`.
4. Colores solo con tokens semánticos (`bg-background`, `text-foreground`, `bg-primary`, `text-muted-foreground`, `border`, `bg-destructive`). Nunca colores fijos (`bg-slate-50`, `#fff`).
5. El tema claro/oscuro se define con variables CSS en `src/index.css` (`:root` y `.dark`). Todo componente debe verse bien en ambos.
6. Espaciado y tamaños con la escala de Tailwind; nada de valores arbitrarios (`p-[13px]`) salvo justificación.
7. Íconos solo de `lucide-react`, con `aria-hidden` si son decorativos y `aria-label` en botones de solo ícono.
8. Notificaciones con `toast` de `sonner` (éxito, error, info). No uses `alert()`.
9. Fechas, números y moneda con `Intl` y locale `es-CO` (helpers en `src/lib/format.ts`). Todo texto visible en español.
10. Accesibilidad: cada input con `<Label>`, foco visible, navegación por teclado, contraste AA, `role="alert"` en errores.
11. Estados obligatorios en cada vista de datos: cargando (Skeleton), vacío (mensaje + acción), error (mensaje + reintentar).
12. Diseño responsive mobile-first (`sm:`, `md:`, `lg:`).
13. Archivos en kebab-case (`project-card.tsx`), componentes en PascalCase (`ProjectCard`).

## Ejemplo
```tsx
import { FolderPlus } from 'lucide-react'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card'
import { formatDate } from '@/lib/format'

type Props = { name: string; createdAt: string; onArchive: () => Promise<void> }

export function ProjectCard({ name, createdAt, onArchive }: Props) {
  return (
    <Card>
      <CardHeader>
        <CardTitle className="text-foreground">{name}</CardTitle>
      </CardHeader>
      <CardContent className="flex items-center justify-between gap-4">
        <span className="text-muted-foreground text-sm">
          Creado el {formatDate(createdAt)}
        </span>
        <Button
          variant="outline"
          onClick={async () => {
            await onArchive()
            toast.success('Proyecto archivado')
          }}
        >
          <FolderPlus aria-hidden />
          Archivar
        </Button>
      </CardContent>
    </Card>
  )
}
```

## Prohibido
- Colores hexadecimales o de paleta fija en componentes.
- Librerías de componentes distintas de shadcn/ui (MUI, Ant, Mantine...).
- Textos en inglés en la UI.
- `toLocaleString()` sin locale o formateo manual de fechas.
- Componentes sin estados de carga, vacío y error.

## Verificación
- Revisa la pantalla en tema claro y oscuro.
- `npm run lint && npm run format:check` sin errores.
