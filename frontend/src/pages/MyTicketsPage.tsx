import { useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { Button, Group, SimpleGrid, Skeleton, Stack, Text, Title } from '@mantine/core'
import { notifications } from '@mantine/notifications'
import { IconTicket, IconTicketOff } from '@tabler/icons-react'
import { getErrorMessage } from '../api'
import { ConfirmActionModal } from '../components/common/ConfirmActionModal'
import { EmptyState, ErrorState } from '../components/common/FeedbackStates'
import { TicketCard } from '../components/tickets/TicketCard'
import { ROUTES } from '../config/routes'
import { useCancelReservation, useMyReservations } from '../hooks'
import { sortReservationsNewestFirst } from '../lib/catalogMappers'
import type { ReservationDto } from '../types'

export function MyTicketsPage() {
  const { data: reservations = [], isPending, isError, error, refetch } = useMyReservations()
  const cancelReservation = useCancelReservation()
  const [reservationToCancel, setReservationToCancel] = useState<ReservationDto | null>(null)

  const sortedReservations = useMemo(() => sortReservationsNewestFirst(reservations), [reservations])

  const closeModal = () => setReservationToCancel(null)

  const handleConfirmCancel = () => {
    if (!reservationToCancel) return
    const { id, ticketCode } = reservationToCancel
    cancelReservation.mutate(id, {
      onSuccess: () => {
        notifications.show({
          color: 'green',
          title: 'Reservation cancelled',
          message: `Ticket ${ticketCode} has been cancelled.`,
        })
        closeModal()
      },
      onError: (cancelError) => {
        notifications.show({
          color: 'red',
          title: 'Cancellation failed',
          message: getErrorMessage(cancelError),
        })
      },
    })
  }

  return (
    <Stack gap="lg">
      <Group justify="space-between">
        <Title order={2}>My Tickets</Title>
        {!isPending && !isError && (
          <Text c="dimmed" size="sm">
            {reservations.length} reservations
          </Text>
        )}
      </Group>

      {isPending && (
        <SimpleGrid cols={{ base: 1, md: 2 }} spacing="lg">
          {Array.from({ length: 4 }, (_, index) => (
            <Skeleton key={index} h={190} radius="lg" />
          ))}
        </SimpleGrid>
      )}
      {isError && <ErrorState error={error} onRetry={() => void refetch()} />}
      {!isPending && !isError && reservations.length === 0 && (
        <EmptyState
          icon={<IconTicketOff size={48} stroke={1.5} />}
          title="You have no tickets yet"
          description="Find a concert you love and book your first tickets."
          action={
            <Button component={Link} to={ROUTES.HOME} leftSection={<IconTicket size={16} />}>
              Browse concerts
            </Button>
          }
        />
      )}
      {!isPending && !isError && reservations.length > 0 && (
        <SimpleGrid cols={{ base: 1, md: 2 }} spacing="lg">
          {sortedReservations.map((reservation) => (
            <TicketCard key={reservation.id} reservation={reservation} onCancel={setReservationToCancel} />
          ))}
        </SimpleGrid>
      )}

      <ConfirmActionModal
        opened={reservationToCancel !== null}
        onClose={closeModal}
        title="Cancel reservation"
        cancelLabel="Keep tickets"
        confirmLabel="Yes, cancel"
        loading={cancelReservation.isPending}
        onConfirm={handleConfirmCancel}
      >
        Are you sure you want to cancel ticket <strong>{reservationToCancel?.ticketCode}</strong>? The seats will be
        released and this action cannot be undone.
      </ConfirmActionModal>
    </Stack>
  )
}

export default MyTicketsPage
