import { Badge, Card, Group, SimpleGrid, Skeleton, Stack, Table, Text, Title } from '@mantine/core'
import { useArtists, useVenues } from '../../hooks'
import { formatInteger } from '../../lib/formatters'
import { ErrorState } from '../common/FeedbackStates'
import { CreateArtistCard } from './CreateArtistCard'
import { CreateVenueCard } from './CreateVenueCard'

export function MasterCatalogTab() {
  const artistsQuery = useArtists()
  const venuesQuery = useVenues()

  return (
    <Stack gap="xl">
      <SimpleGrid cols={{ base: 1, md: 2 }} spacing="lg">
        <CreateArtistCard />
        <CreateVenueCard />
      </SimpleGrid>

      <SimpleGrid cols={{ base: 1, md: 2 }} spacing="lg">
        <Card withBorder radius="lg" padding="md" shadow="sm">
          <Stack gap="sm">
            <Group justify="space-between">
              <Title order={5}>Registered Artists</Title>
              <Badge variant="light">{artistsQuery.data?.length ?? 0}</Badge>
            </Group>
            {artistsQuery.isPending && <Skeleton h={140} radius="md" />}
            {artistsQuery.isError && (
              <ErrorState error={artistsQuery.error} onRetry={() => void artistsQuery.refetch()} />
            )}
            {artistsQuery.isSuccess && (
              <Table.ScrollContainer minWidth={340} maxHeight={280}>
                <Table verticalSpacing="xs" highlightOnHover>
                  <Table.Thead>
                    <Table.Tr>
                      <Table.Th>Name</Table.Th>
                      <Table.Th>Genre</Table.Th>
                      <Table.Th>Country</Table.Th>
                    </Table.Tr>
                  </Table.Thead>
                  <Table.Tbody>
                    {artistsQuery.data.map((artist) => (
                      <Table.Tr key={artist.id}>
                        <Table.Td fw={500}>{artist.name}</Table.Td>
                        <Table.Td>{artist.genre}</Table.Td>
                        <Table.Td>{artist.country}</Table.Td>
                      </Table.Tr>
                    ))}
                  </Table.Tbody>
                </Table>
              </Table.ScrollContainer>
            )}
          </Stack>
        </Card>

        <Card withBorder radius="lg" padding="md" shadow="sm">
          <Stack gap="sm">
            <Group justify="space-between">
              <Title order={5}>Registered Venues</Title>
              <Badge variant="light">{venuesQuery.data?.length ?? 0}</Badge>
            </Group>
            {venuesQuery.isPending && <Skeleton h={140} radius="md" />}
            {venuesQuery.isError && (
              <ErrorState error={venuesQuery.error} onRetry={() => void venuesQuery.refetch()} />
            )}
            {venuesQuery.isSuccess && (
              <Table.ScrollContainer minWidth={380} maxHeight={280}>
                <Table verticalSpacing="xs" highlightOnHover>
                  <Table.Thead>
                    <Table.Tr>
                      <Table.Th>Name</Table.Th>
                      <Table.Th>City</Table.Th>
                      <Table.Th ta="right">Capacity</Table.Th>
                    </Table.Tr>
                  </Table.Thead>
                  <Table.Tbody>
                    {venuesQuery.data.map((venue) => (
                      <Table.Tr key={venue.id}>
                        <Table.Td fw={500}>
                          <Text size="sm" fw={500}>
                            {venue.name}
                          </Text>
                          <Text size="xs" c="dimmed">
                            {venue.address}
                          </Text>
                        </Table.Td>
                        <Table.Td>{venue.city}</Table.Td>
                        <Table.Td ta="right">{formatInteger(venue.capacity)}</Table.Td>
                      </Table.Tr>
                    ))}
                  </Table.Tbody>
                </Table>
              </Table.ScrollContainer>
            )}
          </Stack>
        </Card>
      </SimpleGrid>
    </Stack>
  )
}
