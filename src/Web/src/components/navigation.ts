import type { LucideIcon } from 'lucide-react'
import { House, StickyNote } from 'lucide-react'

// Navegación declarativa de la app. Cada módulo agrega aquí sus entradas (en F1 se filtran por permiso).
export type NavItem = {
  to: '/' | '/samples/notes'
  label: string
  icon: LucideIcon
}

export const navItems: NavItem[] = [
  { to: '/', label: 'Inicio', icon: House },
  { to: '/samples/notes', label: 'Notas de ejemplo', icon: StickyNote },
]
