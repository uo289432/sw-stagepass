import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Button, Card, Group, Image, Progress, Stack, Text, ThemeIcon } from '@mantine/core'
import { IconCalendarEvent, IconMapPin, IconMicrophone2 } from '@tabler/icons-react'
import { buildConcertDetailPath } from '../../config/routes'
import { getAvailabilityMetrics } from '../../lib/availability'
import { formatDateTime, formatInteger } from '../../lib/formatters'
import type { ConcertListDto } from '../../types'
import { ConcertStatusBadge } from './ConcertStatusBadge'

export function ConcertCard({ concert }: { concert: ConcertListDto }) {
  const { artist, venue } = concert
  const [failedImageUrl, setFailedImageUrl] = useState<string | null>(null)
  const available = concert.availableSeatsSummary
  const totalOnSale = concert.totalSeatsSummary
  const availability = getAvailabilityMetrics(available, totalOnSale)
  const showArtistImage = Boolean(artist.imageUrl) && failedImageUrl !== artist.imageUrl

  return (
    <Card withBorder radius="lg" padding="lg" shadow="sm" h="100%">
      <Card.Section pos="relative">
        {showArtistImage ? (
          <Image
            src={artist.imageUrl}
            alt={artist.name}
            h={190}
            fit="cover"
            style={{ objectPosition: 'center 20%' }}
            onError={() => setFailedImageUrl(artist.imageUrl)}
          />
        ) : (
          <Group
            h={190}
            justify="center"
            style={{
              background:
                'linear-gradient(135deg, var(--mantine-color-indigo-7), var(--mantine-color-violet-6))',
            }}
          >
            <ThemeIcon size={64} radius="xl" variant="white" color="indigo">
              <IconMicrophone2 size={34} />
            </ThemeIcon>
          </Group>
        )}
        <ConcertStatusBadge status={concert.status} variant="filled" pos="absolute" top={12} right={12} />
      </Card.Section>

      <Stack gap="xs" mt="md" style={{ flex: 1 }}>
        <Text fw={700} size="lg" lineClamp={2}>
          {concert.title}
        </Text>
        <Group gap={6} wrap="nowrap">
          <IconMicrophone2 size={16} />
          <Text size="sm" fw={500} truncate>
            {artist.name}
          </Text>
          <Text size="xs" c="dimmed" truncate>
            · {artist.genre}
          </Text>
        </Group>
        <Group gap={6} wrap="nowrap">
          <IconCalendarEvent size={16} />
          <Text size="sm" c="dimmed">
            {formatDateTime(concert.dateUtc)}
          </Text>
        </Group>
        <Group gap={6} wrap="nowrap">
          <IconMapPin size={16} />
          <Text size="sm" c="dimmed" truncate>
            {venue.name}, {venue.city}
          </Text>
        </Group>

        <Stack gap={4} mt="auto" pt="sm">
          <Group justify="space-between">
            <Text size="xs" c="dimmed">
              Available tickets
            </Text>
            <Text size="xs" fw={600}>
              {formatInteger(available)} / {formatInteger(totalOnSale)}
            </Text>
          </Group>
          <Progress value={availability.percentage} color={availability.color} size="sm" radius="xl" />
        </Stack>
      </Stack>

      <Button component={Link} to={buildConcertDetailPath(concert.id)} fullWidth mt="md" variant="light">
        View concert
      </Button>
    </Card>
  )
}
