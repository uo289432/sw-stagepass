import type { ConcertListDto, ConcertStatus } from '../types'

export type ConcertSortOrder = 'asc' | 'desc'

export interface ConcertFilters {
  search: string
  city: string | null
  genre: string | null
  status: ConcertStatus | null
  sort: ConcertSortOrder
  onlyMine: boolean
}

export const INITIAL_CONCERT_FILTERS: ConcertFilters = {
  search: '',
  city: null,
  genre: null,
  status: null,
  sort: 'asc',
  onlyMine: false,
}

export function hasActiveConcertFilters(filters: ConcertFilters): boolean {
  return (
    filters.search !== INITIAL_CONCERT_FILTERS.search ||
    filters.city !== INITIAL_CONCERT_FILTERS.city ||
    filters.genre !== INITIAL_CONCERT_FILTERS.genre ||
    filters.status !== INITIAL_CONCERT_FILTERS.status ||
    filters.sort !== INITIAL_CONCERT_FILTERS.sort ||
    filters.onlyMine !== INITIAL_CONCERT_FILTERS.onlyMine
  )
}

export function uniqueSortedStrings(values: string[]): string[] {
  return [...new Set(values)].sort((a, b) => a.localeCompare(b))
}

export function applyConcertFilters(
  concerts: ConcertListDto[],
  filters: ConcertFilters,
  debouncedSearch: string,
  currentUserId?: string,
): ConcertListDto[] {
  const term = debouncedSearch.trim().toLowerCase()
  const direction = filters.sort === 'asc' ? 1 : -1

  return concerts
    .filter((concert) => {
      const matchesSearch =
        !term ||
        concert.title.toLowerCase().includes(term) ||
        concert.artist.name.toLowerCase().includes(term)
      const matchesCity = !filters.city || concert.venue.city === filters.city
      const matchesGenre = !filters.genre || concert.artist.genre === filters.genre
      const matchesStatus = !filters.status || concert.status === filters.status
      const matchesOwner = !filters.onlyMine || (Boolean(currentUserId) && concert.promoterId === currentUserId)
      return matchesSearch && matchesCity && matchesGenre && matchesStatus && matchesOwner
    })
    .sort((a, b) => direction * (new Date(a.dateUtc).getTime() - new Date(b.dateUtc).getTime()))
}
