import { useMemo, useState } from 'react'
import { Button, Card, Skeleton, Stack, Table, Text, Tooltip } from '@mantine/core'
import { notifications } from '@mantine/notifications'
import { IconTicketOff, IconX } from '@tabler/icons-react'
import { getErrorMessage } from '../../api'
import { useAllReservations, useCancelReservation } from '../../hooks'
import { sortReservationsNewestFirst } from '../../lib/catalogMappers'
import { formatCurrency, formatDateTime, shortenId } from '../../lib/formatters'
import type { ReservationDto } from '../../types'
import { ConfirmActionModal } from '../common/ConfirmActionModal'
import { EmptyState, ErrorState } from '../common/FeedbackStates'
import { ReservationStatusBadge } from '../common/ReservationStatusBadge'

export function SupportReservationsTab() {
  const { data: reservations = [], isPending, isError, error, refetch } = useAllReservations()
  const cancelReservation = useCancelReservation()
  const [reservationToCancel, setReservationToCancel] = useState<ReservationDto | null>(null)

  const sortedReservations = useMemo(() => sortReservationsNewestFirst(reservations), [reservations])

  const handleConfirmCancel = async () => {
    if (!reservationToCancel) return
    const { id, ticketCode } = reservationToCancel
    try {
      await cancelReservation.mutateAsync(id)
      notifications.show({
        color: 'green',
        title: 'Reservation cancelled',
        message: `Ticket ${ticketCode} has been cancelled by support.`,
      })
      setReservationToCancel(null)
    } catch (cancelError) {
      notifications.show({
        color: 'red',
        title: 'Cancellation failed',
        message: getErrorMessage(cancelError),
      })
    }
  }

  if (isPending) {
    return (
      <Stack gap="sm">
        {Array.from({ length: 5 }, (_, index) => (
          <Skeleton key={index} h={48} radius="md" />
        ))}
      </Stack>
    )
  }

  if (isError) {
    return <ErrorState error={error} onRetry={() => void refetch()} />
  }

  if (sortedReservations.length === 0) {
    return (
      <EmptyState
        icon={<IconTicketOff size={48} stroke={1.5} />}
        title="No reservations yet"
        description="Reservations made across the platform will appear here."
      />
    )
  }

  return (
    <>
      <Card withBorder radius="lg" padding="md" shadow="sm">
        <Table.ScrollContainer minWidth={880}>
          <Table highlightOnHover verticalSpacing="sm">
            <Table.Thead>
              <Table.Tr>
                <Table.Th>Ticket code</Table.Th>
                <Table.Th>User ID</Table.Th>
                <Table.Th>Zone</Table.Th>
                <Table.Th ta="right">Qty</Table.Th>
                <Table.Th ta="right">Amount</Table.Th>
                <Table.Th>Status</Table.Th>
                <Table.Th>Date</Table.Th>
                <Table.Th ta="right">Actions</Table.Th>
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {sortedReservations.map((reservation) => {
                const isConfirmed = reservation.status === 'Confirmed'
                return (
                  <Table.Tr key={reservation.id}>
                    <Table.Td>
                      <Text ff="monospace" fw={700} size="sm">
                        {reservation.ticketCode}
                      </Text>
                    </Table.Td>
                    <Table.Td>
                      <Tooltip label={reservation.userId}>
                        <Text ff="monospace" size="xs" c="dimmed">
                          {shortenId(reservation.userId)}
                        </Text>
                      </Tooltip>
                    </Table.Td>
                    <Table.Td>{reservation.zoneName ?? '—'}</Table.Td>
                    <Table.Td ta="right">{reservation.quantity}</Table.Td>
                    <Table.Td ta="right" fw={600}>
                      {formatCurrency(reservation.totalPrice)}
                    </Table.Td>
                    <Table.Td>
                      <ReservationStatusBadge status={reservation.status} />
                    </Table.Td>
                    <Table.Td>{formatDateTime(reservation.createdAtUtc)}</Table.Td>
                    <Table.Td ta="right">
                      {isConfirmed && (
                        <Button
                          size="xs"
                          color="red"
                          variant="light"
                          leftSection={<IconX size={14} />}
                          onClick={() => setReservationToCancel(reservation)}
                        >
                          Cancel
                        </Button>
                      )}
                    </Table.Td>
                  </Table.Tr>
                )
              })}
            </Table.Tbody>
          </Table>
        </Table.ScrollContainer>
      </Card>

      <ConfirmActionModal
        opened={reservationToCancel !== null}
        onClose={() => setReservationToCancel(null)}
        title="Cancel reservation (Admin Support)"
        cancelLabel="Keep reservation"
        confirmLabel="Yes, cancel reservation"
        loading={cancelReservation.isPending}
        onConfirm={() => void handleConfirmCancel()}
      >
        Are you sure you want to cancel ticket <strong>{reservationToCancel?.ticketCode}</strong> for user{' '}
        <code>{reservationToCancel?.userId}</code>? The reserved seats will be released immediately.
      </ConfirmActionModal>
    </>
  )
}
