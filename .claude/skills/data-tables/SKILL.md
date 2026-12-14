---
name: data-tables
description: Tablas de datos con TanStack Table v9 y los componentes Table de shadcn/ui - columnas tipadas, paginación y orden del lado del servidor sincronizados con search params. Úsala al mostrar listas tabulares.
---

# Tablas de datos (TanStack Table v9)

## Cuándo usarla
- Al mostrar una lista de registros en formato de tabla.

## Reglas
1. Usa la API v9: `tableFeatures`, `createColumnHelper<typeof features, T>()`, `useTable` y `table.FlexRender`. No uses `useReactTable` ni `flexRender` de v8.
2. Define `features` y `columns` fuera del componente (referencias estables).
3. Paginación, orden y filtros son del servidor: `manualPagination`, `manualSorting`, `manualFiltering` en `true`. El estado vive en los search params de la ruta (skill `routing`), no en `useState`.
4. Al cambiar orden o filtros, vuelve a la página 1 navegando con los nuevos search params.
5. Renderiza con los componentes `Table`, `TableHeader`, `TableRow`, `TableHead`, `TableBody`, `TableCell` de `src/components/ui/table`.
6. Columna de acciones con `DropdownMenu`, mostrando solo acciones permitidas (`usePermission`).
7. Formatea fechas y números en la celda con los helpers de `src/lib/format.ts` (es-CO).
8. Muestra estado vacío dentro del `TableBody` cuando no hay filas.
9. Usa `getRowId` con el `id` del registro.
10. Para listas grandes (keyset) usa "Anterior/Siguiente" con el cursor; para offset, paginación numerada.

## Ejemplo
```tsx
import { createColumnHelper, tableFeatures, useTable } from '@tanstack/react-table'
import type { ProjectSummary } from '@/api/generated/model'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table'
import { formatDate } from '@/lib/format'

const features = tableFeatures({})
const helper = createColumnHelper<typeof features, ProjectSummary>()
const columns = helper.columns([
  helper.accessor('name', { header: 'Nombre' }),
  helper.accessor('createdAt', { header: 'Creado', cell: (info) => formatDate(info.getValue()) }),
])

export function ProjectsTable({ rows }: { rows: ProjectSummary[] }) {
  const table = useTable({ features, columns, data: rows, getRowId: (row) => row.id })
  return (
    <Table>
      <TableHeader>
        {table.getHeaderGroups().map((group) => (
          <TableRow key={group.id}>
            {group.headers.map((header) => (
              <TableHead key={header.id}>{header.isPlaceholder ? null : <table.FlexRender header={header} />}</TableHead>
            ))}
          </TableRow>
        ))}
      </TableHeader>
      <TableBody>
        {table.getRowModel().rows.length === 0 ? (
          <TableRow><TableCell colSpan={columns.length}>No hay proyectos.</TableCell></TableRow>
        ) : (
          table.getRowModel().rows.map((row) => (
            <TableRow key={row.id}>
              {row.getAllCells().map((cell) => <TableCell key={cell.id}><table.FlexRender cell={cell} /></TableCell>)}
            </TableRow>
          ))
        )}
      </TableBody>
    </Table>
  )
}
```

## Prohibido
- Paginar u ordenar en el cliente datos que vienen paginados del servidor.
- Estado de tabla en `useState` cuando debe estar en la URL.
- Columnas o `features` definidos dentro del componente sin memoizar.
- Mostrar acciones que el usuario no tiene permiso de ejecutar.
