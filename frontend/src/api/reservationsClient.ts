import { httpClient } from './httpClient'
import type { CreateReservationRequest, ReservationDto } from '../types/models'

export const reservationsClient = {
  /** Idempotency-Key prevents duplicate reservations on client retries (max 200 chars). */
  async createReservation(
    payload: CreateReservationRequest,
    idempotencyKey: string,
  ): Promise<ReservationDto> {
    const { data } = await httpClient.post<ReservationDto>('/api/reservations', payload, {
      headers: { 'Idempotency-Key': idempotencyKey },
    })
    return data
  },

  async getMyReservations(): Promise<ReservationDto[]> {
    const { data } = await httpClient.get<ReservationDto[]>('/api/reservations/mine')
    return data
  },

  /** Restricted to Admin role. */
  async getAllReservations(): Promise<ReservationDto[]> {
    const { data } = await httpClient.get<ReservationDto[]>('/api/reservations')
    return data
  },

  async cancelReservation(id: string): Promise<void> {
    await httpClient.delete(`/api/reservations/${encodeURIComponent(id)}`)
  },
}
