import { useMemo, useState } from 'react'
import { Alert, Button, Group, Modal, Select, SimpleGrid, Stack, Textarea, TextInput } from '@mantine/core'
import { isNotEmpty, useForm } from '@mantine/form'
import { notifications } from '@mantine/notifications'
import { IconAlertTriangle } from '@tabler/icons-react'
import { getErrorMessage } from '../../api'
import { useArtists, useUpdateConcert, useVenues } from '../../hooks'
import { toArtistSelectOptions, toVenueSelectOptions } from '../../lib/catalogMappers'
import {
  isFutureLocalDateTime,
  localDateTimeInputToIsoUtc,
  toLocalDateTimeInputValue,
} from '../../lib/formatters'
import type { ConcertManagementDto, UpdateConcertInput } from '../../types'

export interface EditConcertModalProps {
  concert: ConcertManagementDto | null
  opened: boolean
  onClose: () => void
}

interface EditConcertFormValues {
  title: string
  description: string
  artistId: string
  venueId: string
  dateLocal: string
}

function EditConcertForm({ concert, onClose }: { concert: ConcertManagementDto; onClose: () => void }) {
  const { data: artists = [] } = useArtists()
  const { data: venues = [] } = useVenues()
  const updateConcert = useUpdateConcert()
  const [submitError, setSubmitError] = useState<string | null>(null)

  const initialDateLocal = useMemo(() => toLocalDateTimeInputValue(concert.dateUtc), [concert.dateUtc])
  const artistOptions = useMemo(() => toArtistSelectOptions(artists), [artists])
  const venueOptions = useMemo(() => toVenueSelectOptions(venues), [venues])

  const form = useForm<EditConcertFormValues>({
    mode: 'controlled',
    initialValues: {
      title: concert.title,
      description: concert.description,
      artistId: concert.artistId,
      venueId: concert.venueId,
      dateLocal: initialDateLocal,
    },
    validate: {
      title: isNotEmpty('Title is required'),
      description: isNotEmpty('Description is required'),
      artistId: isNotEmpty('Artist is required'),
      venueId: isNotEmpty('Venue is required'),
      dateLocal: (value) => {
        if (!value || Number.isNaN(new Date(value).getTime())) return 'Enter a valid date and time'
        if (value !== initialDateLocal && !isFutureLocalDateTime(value)) {
          return 'New concert date must be in the future'
        }
        return null
      },
    },
  })

  const handleSubmit = async (values: EditConcertFormValues) => {
    setSubmitError(null)
    const input: UpdateConcertInput = {
      id: concert.id,
      title: values.title.trim(),
      description: values.description.trim(),
      artistId: values.artistId,
      venueId: values.venueId,
      ...(values.dateLocal !== initialDateLocal
        ? { dateUtc: localDateTimeInputToIsoUtc(values.dateLocal) }
        : {}),
    }

    try {
      await updateConcert.mutateAsync(input)
      notifications.show({
        color: 'green',
        title: 'Concert updated',
        message: `"${values.title.trim()}" has been updated.`,
      })
      onClose()
    } catch (error) {
      setSubmitError(getErrorMessage(error))
    }
  }

  return (
    <form onSubmit={form.onSubmit(handleSubmit)} noValidate>
      <Stack gap="md">
        {submitError && (
          <Alert color="red" variant="light" icon={<IconAlertTriangle size={18} />}>
            {submitError}
          </Alert>
        )}
        <TextInput label="Title" required {...form.getInputProps('title')} />
        <Textarea label="Description" minRows={3} required {...form.getInputProps('description')} />
        <SimpleGrid cols={{ base: 1, sm: 2 }} spacing="sm">
          <Select label="Artist" data={artistOptions} searchable required {...form.getInputProps('artistId')} />
          <Select label="Venue" data={venueOptions} searchable required {...form.getInputProps('venueId')} />
        </SimpleGrid>
        <SimpleGrid cols={{ base: 1, sm: 2 }} spacing="sm">
          <TextInput label="Date & time" type="datetime-local" required {...form.getInputProps('dateLocal')} />
        </SimpleGrid>
        <Group justify="flex-end" mt="xs">
          <Button variant="default" onClick={onClose} disabled={updateConcert.isPending}>
            Cancel
          </Button>
          <Button type="submit" loading={updateConcert.isPending}>
            Save changes
          </Button>
        </Group>
      </Stack>
    </form>
  )
}

export function EditConcertModal({ concert, opened, onClose }: EditConcertModalProps) {
  return (
    <Modal opened={opened && concert !== null} onClose={onClose} title="Edit concert" size="lg" centered>
      {concert && <EditConcertForm key={concert.id} concert={concert} onClose={onClose} />}
    </Modal>
  )
}
