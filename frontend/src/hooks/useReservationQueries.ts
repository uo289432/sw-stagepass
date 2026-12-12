import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { reservationsClient } from '../api'
import { queryKeys } from '../config/queryClient'
import type { CreateReservationRequest } from '../types'

export function useMyReservations() {
  return useQuery({
    queryKey: queryKeys.reservations.mine(),
    queryFn: () => reservationsClient.getMyReservations(),
  })
}

export function useAllReservations(enabled = true) {
  return useQuery({
    queryKey: queryKeys.reservations.adminAll(),
    queryFn: () => reservationsClient.getAllReservations(),
    enabled,
  })
}

interface CreateReservationVariables {
  payload: CreateReservationRequest
  idempotencyKey: string
  concertId: string
}

export function useCreateReservation() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ payload, idempotencyKey }: CreateReservationVariables) =>
      reservationsClient.createReservation(payload, idempotencyKey),
    onSuccess: (_reservation, { concertId }) => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.reservations.all })
      void queryClient.invalidateQueries({ queryKey: queryKeys.inventory.byConcert(concertId) })
      void queryClient.invalidateQueries({ queryKey: queryKeys.concerts.all })
    },
  })
}

export function useCancelReservation() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (reservationId: string) => reservationsClient.cancelReservation(reservationId),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.reservations.all })
      void queryClient.invalidateQueries({ queryKey: queryKeys.inventory.all })
      void queryClient.invalidateQueries({ queryKey: queryKeys.concerts.all })
    },
  })
}
