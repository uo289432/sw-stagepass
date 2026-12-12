export const ROUTES = {
  HOME: '/',
  LOGIN: '/login',
  REGISTER: '/register',
  CONCERT_DETAIL: '/concerts/:id',
  CHECKOUT: '/checkout',
  MY_TICKETS: '/my-tickets',
  STUDIO: '/studio',
} as const

export type AppRoute = (typeof ROUTES)[keyof typeof ROUTES]

export function buildConcertDetailPath(concertId: string): string {
  return ROUTES.CONCERT_DETAIL.replace(':id', encodeURIComponent(concertId))
}
