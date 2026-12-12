import { Paper, Select, SimpleGrid, Switch, TextInput } from '@mantine/core'
import { IconSearch } from '@tabler/icons-react'
import type { ConcertFilters, ConcertSortOrder } from '../../lib/concertFilters'
import { CONCERT_STATUSES, type ConcertStatus } from '../../types'

const STATUS_OPTIONS = CONCERT_STATUSES.map((status) => ({
  value: status,
  label: status,
}))

const SORT_OPTIONS = [
  { value: 'asc', label: 'Date: soonest first' },
  { value: 'desc', label: 'Date: latest first' },
]

export interface ConcertFiltersBarProps {
  filters: ConcertFilters
  cityOptions: string[]
  genreOptions: string[]
  showOnlyMineToggle?: boolean
  onChange: <K extends keyof ConcertFilters>(key: K, value: ConcertFilters[K]) => void
}

export function ConcertFiltersBar({
  filters,
  cityOptions,
  genreOptions,
  showOnlyMineToggle = false,
  onChange,
}: ConcertFiltersBarProps) {
  return (
    <Paper withBorder radius="lg" p="md">
      <SimpleGrid cols={{ base: 1, sm: 2, lg: 5 }} spacing="sm">
        <TextInput
          label="Search"
          placeholder="Concert or artist"
          leftSection={<IconSearch size={16} />}
          value={filters.search}
          onChange={(event) => onChange('search', event.currentTarget.value)}
        />
        <Select
          label="City"
          placeholder="All cities"
          data={cityOptions}
          value={filters.city}
          onChange={(value) => onChange('city', value)}
          clearable
          searchable
        />
        <Select
          label="Genre"
          placeholder="All genres"
          data={genreOptions}
          value={filters.genre}
          onChange={(value) => onChange('genre', value)}
          clearable
          searchable
        />
        <Select
          label="Status"
          placeholder="Any status"
          data={STATUS_OPTIONS}
          value={filters.status}
          onChange={(value) => onChange('status', value as ConcertStatus | null)}
          clearable
        />
        <Select
          label="Sort by"
          data={SORT_OPTIONS}
          value={filters.sort}
          onChange={(value) => onChange('sort', (value as ConcertSortOrder | null) ?? 'asc')}
          allowDeselect={false}
        />
      </SimpleGrid>
      {showOnlyMineToggle && (
        <Switch
          mt="sm"
          label="Show only my concerts"
          checked={filters.onlyMine}
          onChange={(event) => onChange('onlyMine', event.currentTarget.checked)}
        />
      )}
    </Paper>
  )
}
