// TypeScript contracts aligned with StagePass backend DTOs.
// GUIDs and dates (UTC DateTime) serialize as ISO strings; decimal values serialize as numbers.

// ===================== Auth (Ticketing REST /api/auth) =====================

export const USER_ROLES = ['Fan', 'Promoter', 'Admin'] as const
export type UserRole = (typeof USER_ROLES)[number]

export interface UserDto {
  id: string
  email: string
  fullName: string
  role: UserRole
}

/** Backend serializes OAuth-style token fields in snake_case via JsonPropertyName. */
export interface LoginResponse {
  access_token: string
  token_type: string
  expires_in: number
  user: UserDto
}

export interface LoginRequest {
  email: string
  password: string
}

export interface RegisterRequest {
  email: string
  fullName: string
  password: string
  role: UserRole
}

// ===================== Ticketing (REST /api/inventory, /api/reservations) =====================

export interface TicketZoneDto {
  id: string
  concertId: string
  name: string
  price: number
  totalSeats: number
  availableSeats: number
}

export interface ConcertInventoryDto {
  concertId: string
  zones: TicketZoneDto[]
}

export interface CreateTicketZoneRequest {
  name: string
  price: number
  totalSeats: number
}

export const RESERVATION_STATUSES = ['Confirmed', 'Cancelled'] as const
export type ReservationStatus = (typeof RESERVATION_STATUSES)[number]

export interface ReservationDto {
  id: string
  userId: string
  ticketZoneId: string
  concertId: string | null
  zoneName: string | null
  quantity: number
  totalPrice: number
  ticketCode: string
  status: ReservationStatus
  createdAtUtc: string
}

export interface CreateReservationRequest {
  ticketZoneId: string
  /** Allowed range enforced by the backend: between 1 and 10 tickets. */
  quantity: number
}

/** RFC 7807 ProblemDetails / ValidationProblemDetails returned by ASP.NET Core. */
export interface ApiProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  instance?: string
  traceId?: string
  errors?: Record<string, string[]>
}

// ===================== Catalog (GraphQL + Deezer) =====================

export const ARTIST_METADATA_SOURCES = ['Deezer', 'NotFound', 'Fallback'] as const
export type ArtistMetadataSource = (typeof ARTIST_METADATA_SOURCES)[number]

export interface ArtistAlbumDto {
  title: string
  releaseDate: string | null
  coverUrl: string | null
}

export interface ArtistTrackDto {
  title: string
  durationSeconds: number
  previewUrl: string | null
}

export interface ArtistExternalInfoDto {
  deezerId: number | null
  pictureUrl: string | null
  fansCount: number | null
  deezerUrl: string | null
  topAlbums: ArtistAlbumDto[]
  topTracks: ArtistTrackDto[]
  source: ArtistMetadataSource
}

export interface ArtistDto {
  id: string
  name: string
  genre: string
  country: string
  bio: string
  imageUrl: string | null
  externalInfo?: ArtistExternalInfoDto | null
}

export interface VenueDto {
  id: string
  name: string
  city: string
  address: string
  capacity: number
}

export const CONCERT_STATUSES = ['Published', 'SoldOut', 'Cancelled'] as const
export type ConcertStatus = (typeof CONCERT_STATUSES)[number]

export interface ConcertDto {
  id: string
  title: string
  description: string
  dateUtc: string
  status: ConcertStatus
  availableSeatsSummary: number
  totalSeatsSummary: number
  promoterId: string
  artistId: string
  venueId: string
  createdAtUtc: string
  artist: ArtistDto
  venue: VenueDto
}

export interface ConcertListDto {
  id: string
  title: string
  dateUtc: string
  status: ConcertStatus
  availableSeatsSummary: number
  totalSeatsSummary: number
  promoterId: string
  artist: Pick<ArtistDto, 'name' | 'genre' | 'imageUrl'>
  venue: Pick<VenueDto, 'name' | 'city'>
}

export type ConcertManagementDto = Pick<
  ConcertDto,
  | 'id'
  | 'title'
  | 'description'
  | 'dateUtc'
  | 'status'
  | 'availableSeatsSummary'
  | 'totalSeatsSummary'
  | 'promoterId'
  | 'artistId'
  | 'venueId'
> & {
  artist: Pick<ArtistDto, 'name'>
  venue: Pick<VenueDto, 'name' | 'city'>
}

export interface CreateConcertInput {
  title: string
  description: string
  dateUtc: string
  artistId: string
  venueId: string
  availableSeatsSummary?: number | null
}

export interface UpdateConcertInput {
  id: string
  title?: string | null
  description?: string | null
  dateUtc?: string | null
  status?: ConcertStatus | null
  availableSeatsSummary?: number | null
  artistId?: string | null
  venueId?: string | null
}

export interface CreateArtistInput {
  name: string
  genre: string
  country: string
  bio: string
  imageUrl?: string | null
}

export interface CreateVenueInput {
  name: string
  city: string
  address: string
  capacity: number
}
