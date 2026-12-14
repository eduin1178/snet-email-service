---
name: frontend-module
description: Estructura de un módulo del frontend (src/modules/<module>) espejo del módulo del backend, y qué va en cada carpeta. Úsala al crear un módulo nuevo en el frontend o al decidir dónde ubicar un archivo.
---

# Módulo del frontend

## Cuándo usarla
- Al empezar la UI de un módulo del backend.
- Cuando dudes dónde poner un componente, hook o esquema.

## Reglas
1. Un módulo del frontend por cada módulo del backend, con el mismo nombre en kebab-case (`Projects` → `src/modules/projects/`).
2. Estructura fija:
   - `components/`: componentes del módulo (kebab-case).
   - `hooks/`: hooks del módulo (queryOptions compuestos, mutaciones con invalidación, realtime).
   - `schemas.ts`: esquemas Zod de formularios y search params que no genera Orval.
   - `index.ts`: exporta solo lo que usan las rutas u otros módulos.
3. `src/routes/` solo contiene archivos de ruta delgados: configuración (loader, search, guard) y un componente que compone piezas del módulo.
4. Un módulo no importa internals de otro módulo: solo su `index.ts`.
5. Código compartido sin dominio va en `src/lib/` (utilidades) o `src/components/` (UI compartida).
6. El cliente HTTP y los tipos vienen de `src/api/generated/` (Orval). No dupliques tipos de la API.
7. Nada de lógica de negocio que ya hace el backend (cálculos, reglas): el frontend solo presenta y valida forma.

## Ejemplo
```
src/
  api/generated/            <- Orval (no editar)
  api/http.ts               <- mutator fetch
  components/ui/            <- shadcn
  lib/                      <- utils, permissions, realtime, query-client, format
  modules/
    projects/
      components/
        project-form.tsx
        projects-table.tsx
      hooks/
        use-archive-project.ts
        use-projects-realtime.ts
      schemas.ts
      index.ts
  routes/
    _app/projects/
      index.tsx             <- lista (delgado)
      $projectId.tsx        <- detalle (delgado)
      new.tsx
```

```ts
// src/modules/projects/index.ts
export { ProjectForm } from './components/project-form'
export { ProjectsTable } from './components/projects-table'
export { projectsSearchSchema } from './schemas'
```

## Prohibido
- Componentes de pantalla completos dentro de `src/routes/`.
- Importar `@/modules/otro/components/...` desde otro módulo.
- Editar archivos en `src/api/generated/`.
- Carpetas genéricas tipo `utils/` o `helpers/` dentro del módulo.
