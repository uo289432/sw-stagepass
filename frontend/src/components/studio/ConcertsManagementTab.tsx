import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Anchor, Badge, Button, Card, Group, Skeleton, Stack, Table } from '@mantine/core'
import { notifications } from '@mantine/notifications'
import { IconBan, IconCalendarOff, IconCalendarPlus, IconEdit, IconPlus } from '@tabler/icons-react'
import { getErrorMessage } from '../../api'
import { buildConcertDetailPath } from '../../config/routes'
import { useAuth } from '../../context'
import { useCancelConcert, useConcertsByPromoter, useConcertsForManagement } from '../../hooks'
import { formatDateTime } from '../../lib/formatters'
import type { ConcertManagementDto } from '../../types'
import { ConfirmActionModal } from '../common/ConfirmActionModal'
import { EmptyState, ErrorState } from '../common/FeedbackStates'
import { ConcertStatusBadge } from '../concerts/ConcertStatusBadge'
import { AddZoneModal } from './AddZoneModal'
import { EditConcertModal } from './EditConcertModal'

export interface ConcertsManagementTabProps {
  onGoToPublish?: () => void
}

export function ConcertsManagementTab({ onGoToPublish }: ConcertsManagementTabProps) {
  const { user, isAdmin } = useAuth()
  const allConcertsQuery = useConcertsForManagement(isAdmin)
  const promoterConcertsQuery = useConcertsByPromoter(user?.id ?? '', !isAdmin && Boolean(user?.id))
  const { data: concerts = [], isPending, isError, error, refetch } = isAdmin
    ? allConcertsQuery
    : promoterConcertsQuery
  const cancelConcert = useCancelConcert()

  const [concertToEdit, setConcertToEdit] = useState<ConcertManagementDto | null>(null)
  const [concertForZone, setConcertForZone] = useState<ConcertManagementDto | null>(null)
  const [concertToCancel, setConcertToCancel] = useState<ConcertManagementDto | null>(null)

  const handleConfirmCancel = async () => {
    if (!concertToCancel) return
    try {
      await cancelConcert.mutateAsync(concertToCancel.id)
      notifications.show({
        color: 'green',
        title: 'Concert cancelled',
        message: `"${concertToCancel.title}" has been cancelled.`,
      })
      setConcertToCancel(null)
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
          <Skeleton key={index} h={52} radius="md" />
        ))}
      </Stack>
    )
  }

  if (isError) {
    return <ErrorState error={error} onRetry={() => void refetch()} />
  }

  if (concerts.length === 0) {
    return (
      <EmptyState
        icon={<IconCalendarOff size={48} stroke={1.5} />}
        title={isAdmin ? 'No concerts available' : 'You have not published any concerts yet'}
        description="Publish your first concert from the Publish Concert tab."
        action={
          onGoToPublish && (
            <Button leftSection={<IconCalendarPlus size={16} />} onClick={onGoToPublish}>
              Publish Concert
            </Button>
          )
        }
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
                <Table.Th>Title</Table.Th>
                <Table.Th>Artist</Table.Th>
                <Table.Th>Venue</Table.Th>
                <Table.Th>Date</Table.Th>
                <Table.Th>Status</Table.Th>
                <Table.Th>Tickets sold</Table.Th>
                <Table.Th ta="right">Actions</Table.Th>
              </Table.Tr>
            </Table.Thead>
            <Table.Tbody>
              {concerts.map((concert) => {
                const canManage = isAdmin || (user !== null && concert.promoterId === user.id)
                const isCancelled = concert.status === 'Cancelled'

                return (
                  <Table.Tr key={concert.id}>
                    <Table.Td fw={600}>
                      <Anchor component={Link} to={buildConcertDetailPath(concert.id)} size="sm" fw={600}>
                        {concert.title}
                      </Anchor>
                    </Table.Td>
                    <Table.Td>{concert.artist.name}</Table.Td>
                    <Table.Td>
                      {concert.venue.name} ({concert.venue.city})
                    </Table.Td>
                    <Table.Td>{formatDateTime(concert.dateUtc)}</Table.Td>
                    <Table.Td>
                      <ConcertStatusBadge status={concert.status} />
                    </Table.Td>
                    <Table.Td>
                      {concert.totalSeatsSummary > 0
                        ? `${Math.round(
                            ((concert.totalSeatsSummary - concert.availableSeatsSummary) /
                              concert.totalSeatsSummary) *
                              100,
                          )}%`
                        : '0%'}
                    </Table.Td>
                    <Table.Td>
                      <Group gap="xs" justify="flex-end" wrap="nowrap">
                        {canManage ? (
                          <>
                            <Button
                              size="xs"
                              variant="light"
                              leftSection={<IconEdit size={14} />}
                              onClick={() => setConcertToEdit(concert)}
                            >
                              Edit
                            </Button>
                            <Button
                              size="xs"
                              variant="light"
                              color="violet"
                              leftSection={<IconPlus size={14} />}
                              onClick={() => setConcertForZone(concert)}
                            >
                              Add zone
                            </Button>
                            <Button
                              size="xs"
                              variant="light"
                              color="red"
                              leftSection={<IconBan size={14} />}
                              disabled={isCancelled}
                              onClick={() => setConcertToCancel(concert)}
                            >
                              Cancel
                            </Button>
                          </>
                        ) : (
                          <Badge color="gray" variant="light">
                            Other promoter
                          </Badge>
                        )}
                      </Group>
                    </Table.Td>
                  </Table.Tr>
                )
              })}
            </Table.Tbody>
          </Table>
        </Table.ScrollContainer>
      </Card>

      <EditConcertModal
        concert={concertToEdit}
        opened={concertToEdit !== null}
        onClose={() => setConcertToEdit(null)}
      />

      <AddZoneModal
        concert={concertForZone}
        opened={concertForZone !== null}
        onClose={() => setConcertForZone(null)}
      />

      <ConfirmActionModal
        opened={concertToCancel !== null}
        onClose={() => setConcertToCancel(null)}
        title="Cancel concert"
        cancelLabel="Keep concert"
        confirmLabel="Yes, cancel concert"
        loading={cancelConcert.isPending}
        onConfirm={() => void handleConfirmCancel()}
      >
        Are you sure you want to cancel <strong>{concertToCancel?.title}</strong>? The concert status will be
        updated to Cancelled and ticket purchases will be blocked.
      </ConfirmActionModal>
    </>
  )
}
