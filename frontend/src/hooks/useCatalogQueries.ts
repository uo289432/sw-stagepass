import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { catalogClient } from '../api'
import { queryKeys } from '../config/queryClient'
import type {
  CreateArtistInput,
  CreateConcertInput,
  CreateVenueInput,
  UpdateConcertInput,
} from '../types'

export function useConcerts(enabled = true) {
  return useQuery({
    queryKey: queryKeys.concerts.list(),
    queryFn: () => catalogClient.getConcerts(),
    enabled,
  })
}

export function useConcertsForManagement(enabled = true) {
  return useQuery({
    queryKey: queryKeys.concerts.managementList(),
    queryFn: () => catalogClient.getConcertsForManagement(),
    enabled,
  })
}

export function useConcertsByPromoter(promoterId: string, enabled = true) {
  return useQuery({
    queryKey: queryKeys.concerts.byPromoter(promoterId),
    queryFn: () => catalogClient.getConcertsByPromoter(promoterId),
    enabled: Boolean(promoterId) && enabled,
  })
}

export function useConcertDetail(concertId: string) {
  return useQuery({
    queryKey: queryKeys.concerts.detail(concertId),
    queryFn: () => catalogClient.getConcertById(concertId),
    enabled: Boolean(concertId),
  })
}

export function useArtists() {
  return useQuery({
    queryKey: queryKeys.artists.all,
    queryFn: () => catalogClient.getArtists(),
  })
}

export function useVenues() {
  return useQuery({
    queryKey: queryKeys.venues.all,
    queryFn: () => catalogClient.getVenues(),
  })
}

export function useCreateConcert() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (input: CreateConcertInput) => catalogClient.createConcert(input),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.concerts.all })
    },
  })
}

export function useUpdateConcert() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (input: UpdateConcertInput) => catalogClient.updateConcert(input),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.concerts.all })
    },
  })
}

export function useCancelConcert() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (concertId: string) => catalogClient.cancelConcert(concertId),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.concerts.all })
    },
  })
}

export function useCreateArtist() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (input: CreateArtistInput) => catalogClient.createArtist(input),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.artists.all })
      void queryClient.invalidateQueries({ queryKey: queryKeys.concerts.all })
    },
  })
}

export function useCreateVenue() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (input: CreateVenueInput) => catalogClient.createVenue(input),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.venues.all })
      void queryClient.invalidateQueries({ queryKey: queryKeys.concerts.all })
    },
  })
}
