import { useState } from 'react'
import { Alert, Badge, Button, Group, Modal, NumberInput, SimpleGrid, Stack, Text, TextInput } from '@mantine/core'
import { hasLength, useForm } from '@mantine/form'
import { notifications } from '@mantine/notifications'
import { IconAlertTriangle } from '@tabler/icons-react'
import { getErrorMessage } from '../../api'
import { useConcertZones, useCreateZone } from '../../hooks'
import { formatCurrency } from '../../lib/formatters'
import { validateNumberInRange, validatePositiveInteger } from '../../lib/validators'
import type { ConcertManagementDto } from '../../types'

export interface AddZoneModalProps {
  concert: ConcertManagementDto | null
  opened: boolean
  onClose: () => void
}

interface ZoneFormValues {
  name: string
  price: number | string
  totalSeats: number | string
}

const MAX_SEATS_PER_ZONE = 1_000_000
const MAX_ZONE_PRICE = 99_999_999.99

function AddZoneForm({ concert, onClose }: { concert: ConcertManagementDto; onClose: () => void }) {
  const { data: existingZones = [] } = useConcertZones(concert.id)
  const createZone = useCreateZone()
  const [submitError, setSubmitError] = useState<string | null>(null)

  const form = useForm<ZoneFormValues>({
    mode: 'controlled',
    initialValues: { name: '', price: '', totalSeats: '' },
    validate: {
      name: hasLength({ min: 1, max: 100 }, 'Zone name must be between 1 and 100 characters'),
      price: validateNumberInRange('Price', 0.01, MAX_ZONE_PRICE),
      totalSeats: validatePositiveInteger('Total seats', MAX_SEATS_PER_ZONE),
    },
  })

  const handleSubmit = async (values: ZoneFormValues) => {
    setSubmitError(null)
    try {
      const created = await createZone.mutateAsync({
        concertId: concert.id,
        payload: {
          name: values.name.trim(),
          price: Number(values.price),
          totalSeats: Number(values.totalSeats),
        },
      })
      notifications.show({
        color: 'green',
        title: 'Zone added',
        message: `"${created.name}" (${created.totalSeats} seats) added to ${concert.title}.`,
      })
      form.reset()
      onClose()
    } catch (error) {
      setSubmitError(getErrorMessage(error))
    }
  }

  return (
    <form onSubmit={form.onSubmit(handleSubmit)} noValidate>
      <Stack gap="md">
        <Text size="sm" c="dimmed">
          Concert: <strong>{concert.title}</strong>
        </Text>

        {existingZones.length > 0 && (
          <Stack gap={6}>
            <Text size="xs" fw={600} c="dimmed" tt="uppercase">
              Existing zones
            </Text>
            <Group gap="xs">
              {existingZones.map((zone) => (
                <Badge key={zone.id} variant="light" color="gray">
                  {zone.name} · {formatCurrency(zone.price)} ({zone.availableSeats}/{zone.totalSeats})
                </Badge>
              ))}
            </Group>
          </Stack>
        )}

        {submitError && (
          <Alert color="red" variant="light" icon={<IconAlertTriangle size={18} />}>
            {submitError}
          </Alert>
        )}

        <TextInput label="Zone name" placeholder="Golden Circle" required {...form.getInputProps('name')} />
        <SimpleGrid cols={2} spacing="sm">
          <NumberInput
            label="Price"
            placeholder="85.00"
            prefix="€"
            min={0.01}
            max={MAX_ZONE_PRICE}
            decimalScale={2}
            fixedDecimalScale
            allowNegative={false}
            required
            {...form.getInputProps('price')}
          />
          <NumberInput
            label="Capacity (seats)"
            placeholder="150"
            min={1}
            max={MAX_SEATS_PER_ZONE}
            allowDecimal={false}
            allowNegative={false}
            required
            {...form.getInputProps('totalSeats')}
          />
        </SimpleGrid>

        <Group justify="flex-end" mt="xs">
          <Button variant="default" onClick={onClose} disabled={createZone.isPending}>
            Cancel
          </Button>
          <Button type="submit" loading={createZone.isPending}>
            Add zone
          </Button>
        </Group>
      </Stack>
    </form>
  )
}

export function AddZoneModal({ concert, opened, onClose }: AddZoneModalProps) {
  return (
    <Modal opened={opened && concert !== null} onClose={onClose} title="Add ticket zone" centered>
      {concert && <AddZoneForm key={concert.id} concert={concert} onClose={onClose} />}
    </Modal>
  )
}
