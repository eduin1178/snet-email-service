import { z } from 'zod'

// TEMPORAL (F0): módulo de ejemplo. Se elimina al cerrar F1.

// Debe coincidir con Note.TitleMaxLength del backend (la regla real la valida el backend).
export const NOTE_TITLE_MAX_LENGTH = 200

export const noteFormSchema = z.object({
  title: z
    .string()
    .trim()
    .min(1, 'El título es obligatorio.')
    .max(
      NOTE_TITLE_MAX_LENGTH,
      `El título admite máximo ${NOTE_TITLE_MAX_LENGTH} caracteres.`,
    ),
})

export type NoteFormValues = z.infer<typeof noteFormSchema>

// Paginación por cursor en la URL: el cursor es el id de la última nota de la página anterior.
export const notesSearchSchema = z.object({
  cursor: z.uuid().optional().catch(undefined),
})

export type NotesSearch = z.infer<typeof notesSearchSchema>
