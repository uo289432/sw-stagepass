import { useMemo, useState } from 'react'
import { Alert, Button, Card, Group, NumberInput, Select, SimpleGrid, Stack, Textarea, TextInput, Title } from '@mantine/core'
import { isNotEmpty, useForm } from '@mantine/form'
import { notifications } from '@mantine/notifications'
import { IconAlertTriangle, IconCalendarPlus } from '@tabler/icons-react'
import { getErrorMessage } from '../../api'
import { useArtists, useCreateConcert, useVenues } from '../../hooks'
import { toArtistSelectOptions, toVenueSelectOptions } from '../../lib/catalogMappers'
import { localDateTimeInputToIsoUtc, toLocalDateTimeInputValue } from '../../lib/formatters'
import { validateFutureDateTime, validateNonNegativeInteger } from '../../lib/validators'

export interface PublishConcertTabProps {
  onPublished?: () => void
}

function getMinimumDateTimeLocal() {
  const minimum = new Date()
  minimum.setSeconds(0, 0)
  minimum.setMinutes(minimum.getMinutes() + 1)
  return toLocalDateTimeInputValue(minimum.toISOString())
}

interface PublishConcertFormValues {
  title: string
  description: string
  artistId: string
  venueId: string
  dateLocal: string
  availableSeatsSummary: number | string
}

export function PublishConcertTab({ onPublished }: PublishConcertTabProps) {
  const { data: artists = [], isPending: artistsLoading } = useArtists()
  const { data: venues = [], isPending: venuesLoading } = useVenues()
  const createConcert = useCreateConcert()
  const [submitError, setSubmitError] = useState<string | null>(null)
  const [minimumDateTime, setMinimumDateTime] = useState(getMinimumDateTimeLocal)

  const artistOptions = useMemo(() => toArtistSelectOptions(artists), [artists])
  const venueOptions = useMemo(() => toVenueSelectOptions(venues), [venues])

  const form = useForm<PublishConcertFormValues>({
    mode: 'controlled',
    validateInputOnChange: ['dateLocal'],
    initialValues: {
      title: '',
      description: '',
      artistId: '',
      venueId: '',
      dateLocal: '',
      availableSeatsSummary: '',
    },
    validate: {
      title: isNotEmpty('Concert title is required'),
      description: isNotEmpty('Description is required'),
      artistId: isNotEmpty('Select an artist'),
      venueId: isNotEmpty('Select a venue'),
      dateLocal: validateFutureDateTime('Concert date and time must be in the future'),
      availableSeatsSummary: validateNonNegativeInteger('Initial capacity', true),
    },
  })

  const handleSubmit = async (values: PublishConcertFormValues) => {
    setSubmitError(null)
    try {
      const created = await createConcert.mutateAsync({
        title: values.title.trim(),
        description: values.description.trim(),
        artistId: values.artistId,
        venueId: values.venueId,
        dateUtc: localDateTimeInputToIsoUtc(values.dateLocal),
        availableSeatsSummary:
          typeof values.availableSeatsSummary === 'number' ? values.availableSeatsSummary : null,
      })

      notifications.show({
        color: 'green',
        title: 'Concert published',
        message: `"${created.title}" is now live. Ticket zones are being generated automatically via RabbitMQ.`,
      })
      form.reset()
      onPublished?.()
    } catch (error) {
      setSubmitError(getErrorMessage(error))
    }
  }

  const dateInputProps = form.getInputProps('dateLocal')

  return (
    <Card withBorder radius="lg" padding="xl" shadow="sm" w="100%" maw={760} mx="auto">
      <form onSubmit={form.onSubmit(handleSubmit)} noValidate>
        <Stack gap="md">
          <Title order={4}>Publish a new concert</Title>

          {submitError && (
            <Alert color="red" variant="light" icon={<IconAlertTriangle size={18} />}>
              {submitError}
            </Alert>
          )}

          <TextInput
            label="Concert title"
            placeholder="World Tour 2027 — Madrid"
            required
            {...form.getInputProps('title')}
          />

          <Textarea
            label="Description"
            placeholder="Describe the event, doors open time, and special guests..."
            minRows={3}
            required
            {...form.getInputProps('description')}
          />

          <SimpleGrid cols={{ base: 1, sm: 2 }} spacing="md">
            <Select
              label="Artist"
              placeholder={artistsLoading ? 'Loading artists...' : 'Select an artist'}
              data={artistOptions}
              searchable
              required
              disabled={artistsLoading}
              {...form.getInputProps('artistId')}
            />
            <Select
              label="Venue"
              placeholder={venuesLoading ? 'Loading venues...' : 'Select a venue'}
              data={venueOptions}
              searchable
              required
              disabled={venuesLoading}
              {...form.getInputProps('venueId')}
            />
          </SimpleGrid>

          <SimpleGrid cols={{ base: 1, sm: 2 }} spacing="md">
            <TextInput
              label="Date & time"
              type="datetime-local"
              min={minimumDateTime}
              required
              {...dateInputProps}
              onFocus={() => {
                dateInputProps.onFocus?.()
                setMinimumDateTime(getMinimumDateTimeLocal())
              }}
            />
            <NumberInput
              label="Initial available seats (optional)"
              description="Defaults to the selected venue capacity if left blank"
              placeholder="Leave empty for venue capacity"
              min={0}
              allowDecimal={false}
              allowNegative={false}
              {...form.getInputProps('availableSeatsSummary')}
            />
          </SimpleGrid>

          <Group justify="flex-end" mt="xs">
            <Button type="submit" leftSection={<IconCalendarPlus size={16} />} loading={createConcert.isPending}>
              Publish concert
            </Button>
          </Group>
        </Stack>
      </form>
    </Card>
  )
}
