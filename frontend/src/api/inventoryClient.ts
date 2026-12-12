import { isApiError } from './errors'
import { httpClient } from './httpClient'
import type { ConcertInventoryDto, CreateTicketZoneRequest, TicketZoneDto } from '../types/models'

export const inventoryClient = {
  async getZonesByConcert(concertId: string): Promise<TicketZoneDto[]> {
    try {
      const { data } = await httpClient.get<ConcertInventoryDto>(
        `/api/inventory/concerts/${encodeURIComponent(concertId)}`,
      )
      return data.zones
    } catch (error) {
      // Newly published concerts may not have ticket zones provisioned yet.
      if (isApiError(error) && error.status === 404) {
        return []
      }
      throw error
    }
  },

  async createZone(concertId: string, payload: CreateTicketZoneRequest): Promise<TicketZoneDto> {
    const { data } = await httpClient.post<TicketZoneDto>(
      `/api/inventory/concerts/${encodeURIComponent(concertId)}/zones`,
      payload,
    )
    return data
  },
}
