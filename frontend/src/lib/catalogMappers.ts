import { formatInteger } from './formatters'
import type { ArtistDto, ReservationDto, VenueDto } from '../types/models'

export interface SelectOption {
  value: string
  label: string
}

export function toArtistSelectOptions(artists: ArtistDto[]): SelectOption[] {
  return artists.map((artist) => ({
    value: artist.id,
    label: `${artist.name} (${artist.genre})`,
  }))
}

export function toVenueSelectOptions(venues: VenueDto[]): SelectOption[] {
  return venues.map((venue) => ({
    value: venue.id,
    label: `${venue.name} — ${venue.city} (${formatInteger(venue.capacity)} seats)`,
  }))
}

export function sortReservationsNewestFirst(reservations: ReservationDto[]): ReservationDto[] {
  return [...reservations].sort(
    (a, b) => new Date(b.createdAtUtc).getTime() - new Date(a.createdAtUtc).getTime(),
  )
}
