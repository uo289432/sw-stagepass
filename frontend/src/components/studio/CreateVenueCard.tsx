import { useState } from 'react'
import { Alert, Button, Card, Group, NumberInput, SimpleGrid, Stack, TextInput, Title } from '@mantine/core'
import { isNotEmpty, useForm } from '@mantine/form'
import { notifications } from '@mantine/notifications'
import { IconAlertTriangle, IconBuildingStadium, IconPlus } from '@tabler/icons-react'
import { getErrorMessage } from '../../api'
import { useCreateVenue } from '../../hooks'
import { validateNumberInRange, validatePositiveInteger } from '../../lib/validators'

interface CreateVenueFormValues {
  name: string
  city: string
  address: string
  capacity: number | string
  latitude: number | string
  longitude: number | string
}

export function CreateVenueCard() {
  const createVenue = useCreateVenue()
  const [submitError, setSubmitError] = useState<string | null>(null)

  const form = useForm<CreateVenueFormValues>({
    mode: 'controlled',
    initialValues: { name: '', city: '', address: '', capacity: '', latitude: '', longitude: '' },
    validate: {
      name: isNotEmpty('Venue name is required'),
      city: isNotEmpty('City is required'),
      address: isNotEmpty('Address is required'),
      capacity: validatePositiveInteger('Capacity'),
      latitude: validateNumberInRange('Latitude', -90, 90),
      longitude: validateNumberInRange('Longitude', -180, 180),
    },
  })

  const handleSubmit = async (values: CreateVenueFormValues) => {
    setSubmitError(null)
    try {
      const created = await createVenue.mutateAsync({
        name: values.name.trim(),
        city: values.city.trim(),
        address: values.address.trim(),
        capacity: Number(values.capacity),
        latitude: Number(values.latitude),
        longitude: Number(values.longitude),
      })
      notifications.show({
        color: 'green',
        title: 'Venue created',
        message: `"${created.name}" (${created.city}) has been added to the master catalog.`,
      })
      form.reset()
    } catch (error) {
      setSubmitError(getErrorMessage(error))
    }
  }

  return (
    <Card withBorder radius="lg" padding="lg" shadow="sm">
      <form onSubmit={form.onSubmit(handleSubmit)} noValidate>
        <Stack gap="sm">
          <Group gap="xs">
            <IconBuildingStadium size={20} />
            <Title order={4}>New Venue</Title>
          </Group>

          {submitError && (
            <Alert color="red" variant="light" icon={<IconAlertTriangle size={18} />}>
              {submitError}
            </Alert>
          )}

          <SimpleGrid cols={2} spacing="sm">
            <TextInput label="Name" placeholder="WiZink Center" required {...form.getInputProps('name')} />
            <TextInput label="City" placeholder="Madrid" required {...form.getInputProps('city')} />
          </SimpleGrid>
          <TextInput label="Address" placeholder="Av. de Felipe II, s/n" required {...form.getInputProps('address')} />
          <SimpleGrid cols={{ base: 1, sm: 3 }} spacing="sm">
            <NumberInput
              label="Capacity"
              placeholder="15000"
              min={1}
              allowDecimal={false}
              allowNegative={false}
              required
              {...form.getInputProps('capacity')}
            />
            <NumberInput
              label="Latitude"
              placeholder="40.4239"
              min={-90}
              max={90}
              decimalScale={6}
              required
              {...form.getInputProps('latitude')}
            />
            <NumberInput
              label="Longitude"
              placeholder="-3.6716"
              min={-180}
              max={180}
              decimalScale={6}
              required
              {...form.getInputProps('longitude')}
            />
          </SimpleGrid>

          <Button type="submit" mt="xs" leftSection={<IconPlus size={16} />} loading={createVenue.isPending}>
            Create venue
          </Button>
        </Stack>
      </form>
    </Card>
  )
}
