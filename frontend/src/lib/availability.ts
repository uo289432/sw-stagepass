export const LOW_AVAILABILITY_THRESHOLD = 0.15

export interface AvailabilityMetrics {
  percentage: number
  color: 'red' | 'orange' | 'teal'
  isSoldOut: boolean
}

export function getAvailabilityMetrics(available: number, total: number): AvailabilityMetrics {
  const isSoldOut = available <= 0
  const ratio = total > 0 ? available / total : 0
  const percentage = Math.min(Math.max(ratio * 100, 0), 100)

  let color: AvailabilityMetrics['color'] = 'teal'
  if (isSoldOut) {
    color = 'red'
  } else if (ratio <= LOW_AVAILABILITY_THRESHOLD) {
    color = 'orange'
  }

  return { percentage, color, isSoldOut }
}

export interface TicketZonesSummary {
  availableSeats: number
  totalSeats: number
}

export function summarizeTicketZones(
  zones: readonly { availableSeats: number; totalSeats: number }[],
): TicketZonesSummary {
  return zones.reduce<TicketZonesSummary>(
    (totals, zone) => ({
      availableSeats: totals.availableSeats + zone.availableSeats,
      totalSeats: totals.totalSeats + zone.totalSeats,
    }),
    { availableSeats: 0, totalSeats: 0 },
  )
}
