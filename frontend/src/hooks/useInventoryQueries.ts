import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { inventoryClient } from '../api'
import { queryKeys } from '../config/queryClient'
import type { CreateTicketZoneRequest } from '../types'

export function useConcertZones(concertId: string) {
  return useQuery({
    queryKey: queryKeys.inventory.byConcert(concertId),
    queryFn: () => inventoryClient.getZonesByConcert(concertId),
    enabled: Boolean(concertId),
  })
}

interface CreateZoneVariables {
  concertId: string
  payload: CreateTicketZoneRequest
}

export function useCreateZone() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ concertId, payload }: CreateZoneVariables) =>
      inventoryClient.createZone(concertId, payload),
    onSuccess: (_zone, { concertId }) => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.inventory.byConcert(concertId) })
      void queryClient.invalidateQueries({ queryKey: queryKeys.concerts.all })
    },
  })
}
