import {
  createColumnHelper,
  tableFeatures,
  useTable,
} from '@tanstack/react-table'
import type { ListNotesItem } from '@/api/generated/model'
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table'
import { formatDateTime } from '@/lib/format'
import { NoteStatusBadge } from './note-status-badge'

const features = tableFeatures({})
const helper = createColumnHelper<typeof features, ListNotesItem>()
const columns = helper.columns([
  helper.accessor('title', { header: 'Título' }),
  helper.accessor('createdAt', {
    header: 'Creada',
    cell: (info) => formatDateTime(info.getValue()),
  }),
  helper.accessor('processedAt', {
    header: 'Estado',
    cell: (info) => <NoteStatusBadge processedAt={info.getValue()} />,
  }),
])

export function NotesTable({ notes }: { notes: ListNotesItem[] }) {
  const table = useTable({
    features,
    columns,
    data: notes,
    getRowId: (row) => row.id,
  })

  return (
    <Table>
      <TableHeader>
        {table.getHeaderGroups().map((group) => (
          <TableRow key={group.id}>
            {group.headers.map((header) => (
              <TableHead key={header.id}>
                {header.isPlaceholder ? null : (
                  <table.FlexRender header={header} />
                )}
              </TableHead>
            ))}
          </TableRow>
        ))}
      </TableHeader>
      <TableBody>
        {table.getRowModel().rows.length === 0 ? (
          <TableRow>
            <TableCell
              colSpan={columns.length}
              className="text-muted-foreground h-24 text-center"
            >
              Todavía no hay notas. Crea la primera.
            </TableCell>
          </TableRow>
        ) : (
          table.getRowModel().rows.map((row) => (
            <TableRow key={row.id}>
              {row.getAllCells().map((cell) => (
                <TableCell key={cell.id}>
                  <table.FlexRender cell={cell} />
                </TableCell>
              ))}
            </TableRow>
          ))
        )}
      </TableBody>
    </Table>
  )
}
