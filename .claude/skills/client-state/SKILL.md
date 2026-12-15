---
name: client-state
description: Dónde guardar el estado del cliente - URL (search params) para filtros y navegación, estado local de React para UI efímera y Zustand solo para estado global real. Úsala antes de crear cualquier estado en el frontend.
---

# Estado del cliente

## Cuándo usarla
- Antes de agregar `useState`, un contexto o un store.

## Reglas
1. Decide en este orden y detente en el primero que aplique:
   1. ¿Viene del servidor? → TanStack Query (skill `data-fetching`).
   2. ¿Debe sobrevivir a recargar o compartirse por enlace (filtros, página, orden, pestaña, id seleccionado)? → search params validados con Zod (skill `routing`).
   3. ¿Es de un solo componente o subárbol (diálogo abierto, hover, input temporal)? → `useState`/`useReducer`.
   4. ¿Es global, de cliente, y lo usan pantallas no relacionadas (tenant activo, preferencias de UI, tema)? → Zustand.
2. Un store de Zustand por responsabilidad en `src/lib/stores/<name>-store.ts`, con tipos explícitos.
3. Selecciona solo lo que usas: `useStore((s) => s.value)`; nunca el store completo.
4. Usa el middleware `persist` solo para preferencias (tema, densidad), nunca para tokens ni datos sensibles.
5. Acciones del store como funciones dentro del store; nada de `setState` desde componentes.
6. Al cambiar de tenant activo, limpia la caché de Query (`queryClient.clear()`) y navega al inicio.

## Ejemplo
```ts
// src/lib/stores/ui-preferences-store.ts
import { create } from 'zustand'
import { persist } from 'zustand/middleware'

type Density = 'comfortable' | 'compact'

type UiPreferencesState = {
  density: Density
  sidebarCollapsed: boolean
  setDensity: (density: Density) => void
  toggleSidebar: () => void
}

export const useUiPreferences = create<UiPreferencesState>()(
  persist(
    (set) => ({
      density: 'comfortable',
      sidebarCollapsed: false,
      setDensity: (density) => set({ density }),
      toggleSidebar: () => set((s) => ({ sidebarCollapsed: !s.sidebarCollapsed })),
    }),
    { name: 'ui-preferences' },
  ),
)

// uso
const collapsed = useUiPreferences((s) => s.sidebarCollapsed)
```

## Prohibido
- Copiar datos del servidor a Zustand o `useState`.
- Filtros, paginación u orden fuera de la URL.
- Tokens, cookies o datos personales en `localStorage`.
- React Context como store global de datos cambiantes (provoca re-renders masivos).
