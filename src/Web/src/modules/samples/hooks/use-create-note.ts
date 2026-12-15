import { useQueryClient } from '@tanstack/react-query'
import { toast } from 'sonner'
import {
  getListNotesQueryKey,
  useCreateNote as useCreateNoteMutation,
} from '@/api/generated/samples/samples'

export function useCreateNote() {
  const queryClient = useQueryClient()

  return useCreateNoteMutation({
    mutation: {
      onSuccess: async () => {
        await queryClient.invalidateQueries({
          queryKey: getListNotesQueryKey(),
        })
        toast.success('Nota creada')
      },
    },
  })
}
