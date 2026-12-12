import { useMemo, useState } from 'react'
import { Box, Button, Group, Paper, SimpleGrid, Skeleton, Stack, Text, Title } from '@mantine/core'
import { useDebouncedValue } from '@mantine/hooks'
import { IconFilterOff, IconMoodEmpty } from '@tabler/icons-react'
import { EmptyState, ErrorState } from '../components/common/FeedbackStates'
import { ConcertCard } from '../components/concerts/ConcertCard'
import { ConcertFiltersBar } from '../components/concerts/ConcertFiltersBar'
import { useAuth } from '../context'
import { useConcerts } from '../hooks'
import {
  applyConcertFilters,
  hasActiveConcertFilters,
  INITIAL_CONCERT_FILTERS,
  uniqueSortedStrings,
  type ConcertFilters,
} from '../lib/concertFilters'

function HeroSection() {
  return (
    <Paper
      radius="lg"
      p={{ base: 'xl', md: 48 }}
      shadow="sm"
      style={{
        background: 'linear-gradient(135deg, #1e1b4b 0%, #312e81 55%, #4338ca 100%)',
        color: 'var(--mantine-color-white)',
        borderColor: 'transparent',
      }}
    >
      <Stack gap="sm" maw={640}>
        <Title order={1} fz={{ base: 32, md: 44 }} lh={1.1}>
          Live music, one tap away
        </Title>
        <Text size="lg" opacity={0.9}>
          Discover upcoming concerts, explore your favourite artists and secure your tickets in seconds.
        </Text>
      </Stack>
    </Paper>
  )
}

function ConcertGridSkeleton() {
  return (
    <SimpleGrid cols={{ base: 1, sm: 2, lg: 3 }} spacing="lg">
      {Array.from({ length: 6 }, (_, index) => (
        <Skeleton key={index} h={380} radius="lg" />
      ))}
    </SimpleGrid>
  )
}

export function ConcertsPage() {
  const { user, isPromoter } = useAuth()
  const { data: concerts = [], isPending, isError, error, refetch } = useConcerts()
  const [filters, setFilters] = useState<ConcertFilters>(INITIAL_CONCERT_FILTERS)
  const [debouncedSearch] = useDebouncedValue(filters.search, 250)

  const cityOptions = useMemo(() => uniqueSortedStrings(concerts.map((c) => c.venue.city)), [concerts])
  const genreOptions = useMemo(() => uniqueSortedStrings(concerts.map((c) => c.artist.genre)), [concerts])
  const visibleConcerts = useMemo(
    () => applyConcertFilters(concerts, filters, debouncedSearch, user?.id),
    [concerts, filters, debouncedSearch, user?.id],
  )

  const updateFilter = <K extends keyof ConcertFilters>(key: K, value: ConcertFilters[K]) =>
    setFilters((current) => ({ ...current, [key]: value }))

  return (
    <Stack gap="xl">
      <HeroSection />

      <ConcertFiltersBar
        filters={filters}
        cityOptions={cityOptions}
        genreOptions={genreOptions}
        showOnlyMineToggle={isPromoter}
        onChange={updateFilter}
      />

      <Box>
        <Group justify="space-between" mb="md">
          <Title order={3}>Upcoming concerts</Title>
          {!isPending && !isError && (
            <Text c="dimmed" size="sm">
              {visibleConcerts.length} of {concerts.length} concerts
            </Text>
          )}
        </Group>

        {isPending && <ConcertGridSkeleton />}
        {isError && <ErrorState error={error} onRetry={() => void refetch()} />}
        {!isPending && !isError && visibleConcerts.length === 0 && (
          <EmptyState
            icon={<IconMoodEmpty size={48} stroke={1.5} />}
            title="No concerts found"
            description="Try adjusting your search or filters."
            action={
              hasActiveConcertFilters(filters) && (
                <Button
                  variant="light"
                  leftSection={<IconFilterOff size={16} />}
                  onClick={() => setFilters(INITIAL_CONCERT_FILTERS)}
                >
                  Clear filters
                </Button>
              )
            }
          />
        )}
        {!isPending && !isError && visibleConcerts.length > 0 && (
          <SimpleGrid cols={{ base: 1, sm: 2, lg: 3 }} spacing="lg">
            {visibleConcerts.map((concert) => (
              <ConcertCard key={concert.id} concert={concert} />
            ))}
          </SimpleGrid>
        )}
      </Box>
    </Stack>
  )
}

export default ConcertsPage
