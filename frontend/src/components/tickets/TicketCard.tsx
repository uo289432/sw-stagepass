import { Link } from 'react-router-dom'
import { Box, Button, Group, Paper, SimpleGrid, Stack, Text } from '@mantine/core'
import { IconX } from '@tabler/icons-react'
import { buildConcertDetailPath } from '../../config/routes'
import { formatCurrency, formatDateTime } from '../../lib/formatters'
import type { ReservationDto } from '../../types'
import { ReservationStatusBadge } from '../common/ReservationStatusBadge'

export interface TicketCardProps {
  reservation: ReservationDto
  onCancel: (reservation: ReservationDto) => void
}

export function TicketCard({ reservation, onCancel }: TicketCardProps) {
  const isConfirmed = reservation.status === 'Confirmed'

  return (
    <Paper withBorder radius="lg" shadow="sm" style={{ overflow: 'hidden', opacity: isConfirmed ? 1 : 0.65 }}>
      <Group gap={0} wrap="nowrap" align="stretch">
        <Box
          w={10}
          style={{
            background: isConfirmed
              ? 'linear-gradient(180deg, var(--mantine-color-indigo-6), var(--mantine-color-violet-6))'
              : 'var(--mantine-color-gray-5)',
          }}
        />
        <Stack gap="sm" p="lg" style={{ flex: 1 }}>
          <Group justify="space-between" align="flex-start">
            <Stack gap={2}>
              <Text size="xs" tt="uppercase" fw={700} c="dimmed">
                Ticket code
              </Text>
              <Text ff="monospace" fz={22} fw={800} td={isConfirmed ? undefined : 'line-through'}>
                {reservation.ticketCode}
              </Text>
            </Stack>
            <ReservationStatusBadge status={reservation.status} />
          </Group>

          <Box style={{ borderTop: '2px dashed var(--mantine-color-default-border)' }} />

          <SimpleGrid cols={3} spacing="xs">
            <Stack gap={0}>
              <Text size="xs" c="dimmed">
                Zone
              </Text>
              <Text size="sm" fw={600}>
                {reservation.zoneName ?? '—'}
              </Text>
            </Stack>
            <Stack gap={0}>
              <Text size="xs" c="dimmed">
                Quantity
              </Text>
              <Text size="sm" fw={600}>
                {reservation.quantity}
              </Text>
            </Stack>
            <Stack gap={0}>
              <Text size="xs" c="dimmed">
                Total
              </Text>
              <Text size="sm" fw={600}>
                {formatCurrency(reservation.totalPrice)}
              </Text>
            </Stack>
          </SimpleGrid>

          <Group justify="space-between" mt="xs">
            <Text size="xs" c="dimmed">
              Booked on {formatDateTime(reservation.createdAtUtc)}
            </Text>
            <Group gap="xs">
              {reservation.concertId && (
                <Button component={Link} to={buildConcertDetailPath(reservation.concertId)} size="xs" variant="subtle">
                  View concert
                </Button>
              )}
              {isConfirmed && (
                <Button
                  size="xs"
                  color="red"
                  variant="light"
                  leftSection={<IconX size={14} />}
                  onClick={() => onCancel(reservation)}
                >
                  Cancel reservation
                </Button>
              )}
            </Group>
          </Group>
        </Stack>
      </Group>
    </Paper>
  )
}
