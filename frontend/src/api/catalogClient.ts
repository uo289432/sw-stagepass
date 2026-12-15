import { authEvents } from '../lib/authEvents'
import { sessionStorageAdapter } from '../lib/sessionStorage'
import { ApiError } from './errors'
import { httpClient } from './httpClient'
import type {
  ArtistDto,
  ConcertDto,
  ConcertListDto,
  ConcertManagementDto,
  CreateArtistInput,
  CreateConcertInput,
  CreateVenueInput,
  UpdateConcertInput,
  VenueDto,
} from '../types/models'

interface GraphQLErrorItem {
  message: string
  path?: (string | number)[]
  extensions?: {
    code?: string
    [key: string]: unknown
  }
}

interface GraphQLPayload<T> {
  data?: T | null
  errors?: GraphQLErrorItem[]
}

interface MappedGraphQLError {
  status: number
  title: string
  message: string
}

/**
 * Full error code mapping covering HotChocolate ([Authorize]) and GraphQLErrorCodes.cs
 * from the WS.StagePass.Catalog.GraphQL microservice.
 */
const GRAPHQL_ERROR_MAP: Record<string, MappedGraphQLError> = {
  AUTH_NOT_AUTHENTICATED: {
    status: 401,
    title: 'Unauthorized',
    message: 'You must be signed in to perform this action.',
  },
  UNAUTHORIZED: {
    status: 401,
    title: 'Unauthorized',
    message: 'Your session is invalid or has expired. Please sign in again.',
  },
  AUTH_NOT_AUTHORIZED: {
    status: 403,
    title: 'Access denied',
    message: 'You do not have sufficient permissions to perform this action.',
  },
  FORBIDDEN: {
    status: 403,
    title: 'Access denied',
    message: 'Only the owning promoter or an administrator can modify this concert.',
  },
  INVALID_INPUT: {
    status: 400,
    title: 'Invalid input',
    message: 'The submitted data is invalid. Please review the form fields.',
  },
  INVALID_DATE: {
    status: 400,
    title: 'Invalid date',
    message: 'The concert date must be in the future.',
  },
  INVALID_STATUS: {
    status: 400,
    title: 'Invalid status',
    message: 'The specified concert status is not valid.',
  },
  ARTIST_NOT_FOUND: {
    status: 404,
    title: 'Artist not found',
    message: 'The selected artist does not exist in the catalog.',
  },
  VENUE_NOT_FOUND: {
    status: 404,
    title: 'Venue not found',
    message: 'The selected venue does not exist in the catalog.',
  },
  CONCERT_NOT_FOUND: {
    status: 404,
    title: 'Concert not found',
    message: 'The requested concert does not exist or has been removed.',
  },
  CONCERT_ALREADY_CANCELLED: {
    status: 409,
    title: 'Concert already cancelled',
    message: 'This concert has already been cancelled.',
  },
}

function toGraphQLApiError(errors: GraphQLErrorItem[]): ApiError {
  const primary = errors[0]
  const code = primary?.extensions?.code
  const mapped = code ? GRAPHQL_ERROR_MAP[code] : undefined

  if (mapped) {
    if (mapped.status === 401 && sessionStorageAdapter.getToken()) {
      authEvents.emitUnauthorized()
    }
    return new ApiError({
      status: mapped.status,
      title: mapped.title,
      message: primary?.message || mapped.message,
      code,
    })
  }

  const combinedMessage = errors
    .map((item) => item.message)
    .filter(Boolean)
    .join(' ')

  return new ApiError({
    status: 400,
    title: 'Catalog error',
    message: combinedMessage || 'Unable to complete the catalog request.',
    code,
  })
}

async function executeGraphQL<TData>(
  query: string,
  variables?: Record<string, unknown>,
): Promise<TData> {
  const { data: payload } = await httpClient.post<GraphQLPayload<TData>>('/graphql', {
    query,
    variables,
  })

  if (payload.errors && payload.errors.length > 0) {
    throw toGraphQLApiError(payload.errors)
  }

  if (payload.data === undefined || payload.data === null) {
    throw new ApiError({
      status: 500,
      title: 'Empty response',
      message: 'The catalog service returned no data.',
    })
  }

  return payload.data
}

// ===================== Reusable GraphQL field selections =====================

const ARTIST_CORE_FIELDS = `
  id
  name
  genre
  country
  bio
  imageUrl
`

const ARTIST_EXTERNAL_INFO_FIELDS = `
  deezerId
  pictureUrl
  fansCount
  deezerUrl
  source
  topAlbums {
    title
    releaseDate
    coverUrl
  }
  topTracks {
    title
    durationSeconds
    previewUrl
  }
`

const VENUE_CORE_FIELDS = `
  id
  name
  city
  address
  capacity
`

const CONCERT_CORE_FIELDS = `
  id
  title
  description
  dateUtc
  status
  availableSeatsSummary
  totalSeatsSummary
  promoterId
  artistId
  venueId
  createdAtUtc
`

/** Selection used by mutations; excludes external Deezer data. */
const CONCERT_SUMMARY_SELECTION = `
  ${CONCERT_CORE_FIELDS}
  artist { ${ARTIST_CORE_FIELDS} }
  venue { ${VENUE_CORE_FIELDS} }
`

/** Fields consumed by the public concert list and its filters/cards. */
const CONCERT_LIST_SELECTION = `
  id
  title
  dateUtc
  status
  availableSeatsSummary
  totalSeatsSummary
  promoterId
  artist {
    name
    genre
    imageUrl
  }
  venue {
    name
    city
  }
`

/** Fields needed to manage concerts, including opening the edit and zone modals. */
const CONCERT_MANAGEMENT_SELECTION = `
  id
  title
  description
  dateUtc
  status
  availableSeatsSummary
  totalSeatsSummary
  promoterId
  artistId
  venueId
  artist { name }
  venue {
    name
    city
  }
`

/** Full selection WITH Deezer externalInfo exclusively for the concert detail view. */
const CONCERT_DETAIL_SELECTION = `
  ${CONCERT_CORE_FIELDS}
  artist {
    ${ARTIST_CORE_FIELDS}
    externalInfo { ${ARTIST_EXTERNAL_INFO_FIELDS} }
  }
  venue { ${VENUE_CORE_FIELDS} }
`

// ===================== Catalog GraphQL client operations =====================

export const catalogClient = {
  async getConcerts(): Promise<ConcertListDto[]> {
    const data = await executeGraphQL<{ concerts: ConcertListDto[] }>(`
      query GetConcerts {
        concerts(order: { dateUtc: ASC }) {
          ${CONCERT_LIST_SELECTION}
        }
      }
    `)
    return data.concerts
  },

  async getConcertsForManagement(): Promise<ConcertManagementDto[]> {
    const data = await executeGraphQL<{ concerts: ConcertManagementDto[] }>(`
      query GetConcertsForManagement {
        concerts(order: { dateUtc: ASC }) {
          ${CONCERT_MANAGEMENT_SELECTION}
        }
      }
    `)
    return data.concerts
  },

  async getConcertsByPromoter(promoterId: string): Promise<ConcertManagementDto[]> {
    const data = await executeGraphQL<{ concerts: ConcertManagementDto[] }>(
      `query GetConcertsByPromoter($promoterId: UUID!) {
        concerts(where: { promoterId: { eq: $promoterId } }, order: { dateUtc: ASC }) {
          ${CONCERT_MANAGEMENT_SELECTION}
        }
      }`,
      { promoterId },
    )
    return data.concerts
  },

  async getConcertById(id: string): Promise<ConcertDto | null> {
    const data = await executeGraphQL<{ concertById: ConcertDto | null }>(
      `query GetConcertById($id: UUID!) {
        concertById(id: $id) {
          ${CONCERT_DETAIL_SELECTION}
        }
      }`,
      { id },
    )
    return data.concertById
  },

  async getArtists(): Promise<ArtistDto[]> {
    const data = await executeGraphQL<{ artists: ArtistDto[] }>(`
      query GetArtists {
        artists(order: { name: ASC }) {
          ${ARTIST_CORE_FIELDS}
        }
      }
    `)
    return data.artists
  },

  async getVenues(): Promise<VenueDto[]> {
    const data = await executeGraphQL<{ venues: VenueDto[] }>(`
      query GetVenues {
        venues(order: { name: ASC }) {
          ${VENUE_CORE_FIELDS}
        }
      }
    `)
    return data.venues
  },

  async createConcert(input: CreateConcertInput): Promise<ConcertDto> {
    const data = await executeGraphQL<{ createConcert: ConcertDto }>(
      `mutation CreateConcert($input: CreateConcertInput!) {
        createConcert(input: $input) {
          ${CONCERT_SUMMARY_SELECTION}
        }
      }`,
      { input },
    )
    return data.createConcert
  },

  async updateConcert(input: UpdateConcertInput): Promise<ConcertDto> {
    const data = await executeGraphQL<{ updateConcert: ConcertDto }>(
      `mutation UpdateConcert($input: UpdateConcertInput!) {
        updateConcert(input: $input) {
          ${CONCERT_SUMMARY_SELECTION}
        }
      }`,
      { input },
    )
    return data.updateConcert
  },

  async cancelConcert(id: string): Promise<ConcertDto> {
    const data = await executeGraphQL<{ cancelConcert: ConcertDto }>(
      `mutation CancelConcert($id: UUID!) {
        cancelConcert(id: $id) {
          ${CONCERT_SUMMARY_SELECTION}
        }
      }`,
      { id },
    )
    return data.cancelConcert
  },

  async createArtist(input: CreateArtistInput): Promise<ArtistDto> {
    const data = await executeGraphQL<{ createArtist: ArtistDto }>(
      `mutation CreateArtist($input: CreateArtistInput!) {
        createArtist(input: $input) {
          ${ARTIST_CORE_FIELDS}
        }
      }`,
      { input },
    )
    return data.createArtist
  },

  async createVenue(input: CreateVenueInput): Promise<VenueDto> {
    const data = await executeGraphQL<{ createVenue: VenueDto }>(
      `mutation CreateVenue($input: CreateVenueInput!) {
        createVenue(input: $input) {
          ${VENUE_CORE_FIELDS}
        }
      }`,
      { input },
    )
    return data.createVenue
  },
}
