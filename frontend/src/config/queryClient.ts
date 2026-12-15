import { QueryClient } from '@tanstack/react-query'
import { isApiError } from '../api/errors'

const DEFAULT_STALE_TIME_MS = 30_000
const MAX_QUERY_RETRIES = 2

export function createAppQueryClient(): QueryClient {
  return new QueryClient({
    defaultOptions: {
      queries: {
        staleTime: DEFAULT_STALE_TIME_MS,
        refetchOnWindowFocus: false,
        retry: (failureCount, error) => {
          const isClientError = isApiError(error) && error.status >= 400 && error.status < 500
          return !isClientError && failureCount < MAX_QUERY_RETRIES
        },
      },
    },
  })
}

export const queryKeys = {
  concerts: {
    all: ['concerts'] as const,
    list: () => [...queryKeys.concerts.all, 'list'] as const,
    managementList: () => [...queryKeys.concerts.all, 'management-list'] as const,
    byPromoter: (promoterId: string) => [...queryKeys.concerts.all, 'promoter', promoterId] as const,
    detail: (id: string) => [...queryKeys.concerts.all, 'detail', id] as const,
  },
  artists: {
    all: ['artists'] as const,
  },
  venues: {
    all: ['venues'] as const,
  },
  inventory: {
    all: ['inventory'] as const,
    byConcert: (concertId: string) => [...queryKeys.inventory.all, 'concert', concertId] as const,
  },
  reservations: {
    all: ['reservations'] as const,
    mine: () => [...queryKeys.reservations.all, 'mine'] as const,
    adminAll: () => [...queryKeys.reservations.all, 'admin'] as const,
  },
} as const
