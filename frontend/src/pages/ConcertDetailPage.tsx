import { Link, useNavigate, useParams } from 'react-router-dom'
import { Button, Card, Grid, Group, Skeleton, Stack, Text, Title } from '@mantine/core'
import { IconArrowLeft, IconCalendarEvent, IconMapPin, IconMoodSad } from '@tabler/icons-react'
import { EmptyState, ErrorState } from '../components/common/FeedbackStates'
import { ArtistProfileCard } from '../components/concerts/ArtistProfileCard'
import { ConcertStatusBadge } from '../components/concerts/ConcertStatusBadge'
import { TicketSelector, type TicketSelection } from '../components/concerts/TicketSelector'
import { ROUTES } from '../config/routes'
import { useAuth } from '../context'
import { useConcertDetail, useConcertZones } from '../hooks'
import { formatDateTime } from '../lib/formatters'
import type { RedirectState } from '../lib/redirect'
import type { CheckoutState, ConcertDto } from '../types'

function getPurchaseBlockReason(concert: ConcertDto): string | undefined {
  if (concert.status === 'Cancelled') return 'This concert has been cancelled. Tickets are no longer available.'
  if (concert.status === 'SoldOut') return 'This concert is sold out.'
  if (new Date(concert.dateUtc) < new Date()) return 'This concert has already taken place.'
  return undefined
}

function ConcertHeader({ concert }: { concert: ConcertDto }) {
  return (
    <Card withBorder radius="lg" padding="lg" shadow="sm">
      <Stack gap="sm">
        <Group justify="space-between" align="flex-start">
          <Title order={1} fz={{ base: 26, md: 34 }}>
            {concert.title}
          </Title>
          <ConcertStatusBadge status={concert.status} size="lg" />
        </Group>
        <Group gap="lg">
          <Group gap={6}>
            <IconCalendarEvent size={18} />
            <Text>{formatDateTime(concert.dateUtc)}</Text>
          </Group>
          <Group gap={6}>
            <IconMapPin size={18} />
            <Text>
              {concert.venue.name} · {concert.venue.address}, {concert.venue.city}
            </Text>
          </Group>
        </Group>
        <Text c="dimmed" style={{ whiteSpace: 'pre-line' }}>
          {concert.description}
        </Text>
      </Stack>
    </Card>
  )
}

function DetailSkeleton() {
  return (
    <Grid gap="lg">
      <Grid.Col span={{ base: 12, md: 8 }}>
        <Stack>
          <Skeleton h={180} radius="lg" />
          <Skeleton h={420} radius="lg" />
        </Stack>
      </Grid.Col>
      <Grid.Col span={{ base: 12, md: 4 }}>
        <Skeleton h={380} radius="lg" />
      </Grid.Col>
    </Grid>
  )
}

export function ConcertDetailPage() {
  const { id = '' } = useParams<{ id: string }>()
  const navigate = useNavigate()
  const { isAuthenticated } = useAuth()

  // Both queries run in parallel: GraphQL catalog (with Deezer metadata) and REST inventory.
  const concertQuery = useConcertDetail(id)
  const zonesQuery = useConcertZones(id)

  const backLink = (
    <Button component={Link} to={ROUTES.HOME} variant="subtle" leftSection={<IconArrowLeft size={16} />} w="fit-content">
      Back to concerts
    </Button>
  )

  if (concertQuery.isPending) return <DetailSkeleton />
  if (concertQuery.isError) {
    return <ErrorState error={concertQuery.error} onRetry={() => void concertQuery.refetch()} action={backLink} />
  }

  const concert = concertQuery.data
  if (!concert) {
    return (
      <EmptyState
        icon={<IconMoodSad size={48} stroke={1.5} />}
        title="Concert not found"
        description="It may have been removed."
        action={backLink}
      />
    )
  }

  const handleContinue = ({ zone, quantity }: TicketSelection) => {
    const checkoutState: CheckoutState = {
      concert: {
        id: concert.id,
        title: concert.title,
        dateUtc: concert.dateUtc,
        artistName: concert.artist.name,
        venueName: concert.venue.name,
        venueCity: concert.venue.city,
      },
      zone,
      quantity,
    }

    if (!isAuthenticated) {
      const redirectState: RedirectState = {
        from: { pathname: ROUTES.CHECKOUT },
        checkout: checkoutState,
      }
      navigate(ROUTES.LOGIN, { state: redirectState })
      return
    }

    navigate(ROUTES.CHECKOUT, { state: checkoutState })
  }

  return (
    <Stack gap="lg">
      {backLink}
      <Grid gap="lg">
        <Grid.Col span={{ base: 12, md: 8 }}>
          <Stack gap="lg">
            <ConcertHeader concert={concert} />
            <ArtistProfileCard artist={concert.artist} />
          </Stack>
        </Grid.Col>
        <Grid.Col span={{ base: 12, md: 4 }}>
          <div style={{ position: 'sticky', top: 80 }}>
            {zonesQuery.isPending && <Skeleton h={380} radius="lg" />}
            {zonesQuery.isError && <ErrorState error={zonesQuery.error} onRetry={() => void zonesQuery.refetch()} />}
            {zonesQuery.isSuccess && (
              <TicketSelector
                zones={zonesQuery.data}
                disabledReason={getPurchaseBlockReason(concert)}
                onContinue={handleContinue}
              />
            )}
          </div>
        </Grid.Col>
      </Grid>
    </Stack>
  )
}

export default ConcertDetailPage
