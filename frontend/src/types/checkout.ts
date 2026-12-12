import type { TicketZoneDto } from './models'

/** Minimal concert snapshot passed from the detail page to checkout via router state. */
export interface CheckoutConcertSnapshot {
  id: string
  title: string
  dateUtc: string
  artistName: string
  venueName: string
  venueCity: string
}

export interface CheckoutState {
  concert: CheckoutConcertSnapshot
  zone: TicketZoneDto
  quantity: number
}

export function isCheckoutState(value: unknown): value is CheckoutState {
  if (typeof value !== 'object' || value === null) return false
  const candidate = value as Partial<CheckoutState>
  return (
    typeof candidate.concert?.id === 'string' &&
    typeof candidate.zone?.id === 'string' &&
    typeof candidate.quantity === 'number' &&
    candidate.quantity >= 1
  )
}
