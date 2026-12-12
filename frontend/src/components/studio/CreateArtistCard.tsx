import { useState } from 'react'
import { Alert, Button, Card, Group, SimpleGrid, Stack, Textarea, TextInput, Title } from '@mantine/core'
import { isNotEmpty, useForm } from '@mantine/form'
import { notifications } from '@mantine/notifications'
import { IconAlertTriangle, IconMicrophone2, IconPlus } from '@tabler/icons-react'
import { getErrorMessage } from '../../api'
import { useCreateArtist } from '../../hooks'
import { validateOptionalHttpUrl } from '../../lib/validators'

interface CreateArtistFormValues {
  name: string
  genre: string
  country: string
  bio: string
  imageUrl: string
}

export function CreateArtistCard() {
  const createArtist = useCreateArtist()
  const [submitError, setSubmitError] = useState<string | null>(null)

  const form = useForm<CreateArtistFormValues>({
    mode: 'controlled',
    initialValues: { name: '', genre: '', country: '', bio: '', imageUrl: '' },
    validate: {
      name: isNotEmpty('Artist name is required'),
      genre: isNotEmpty('Genre is required'),
      country: isNotEmpty('Country is required'),
      bio: isNotEmpty('Biography is required'),
      imageUrl: validateOptionalHttpUrl(),
    },
  })

  const handleSubmit = async (values: CreateArtistFormValues) => {
    setSubmitError(null)
    try {
      const created = await createArtist.mutateAsync({
        name: values.name.trim(),
        genre: values.genre.trim(),
        country: values.country.trim(),
        bio: values.bio.trim(),
        imageUrl: values.imageUrl.trim() || null,
      })
      notifications.show({
        color: 'green',
        title: 'Artist created',
        message: `"${created.name}" has been added to the master catalog.`,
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
            <IconMicrophone2 size={20} />
            <Title order={4}>New Artist</Title>
          </Group>

          {submitError && (
            <Alert color="red" variant="light" icon={<IconAlertTriangle size={18} />}>
              {submitError}
            </Alert>
          )}

          <TextInput label="Name" placeholder="Arctic Monkeys" required {...form.getInputProps('name')} />
          <SimpleGrid cols={2} spacing="sm">
            <TextInput label="Genre" placeholder="Indie Rock" required {...form.getInputProps('genre')} />
            <TextInput label="Country" placeholder="United Kingdom" required {...form.getInputProps('country')} />
          </SimpleGrid>
          <Textarea label="Biography" placeholder="Short artist bio..." minRows={3} required {...form.getInputProps('bio')} />
          <TextInput
            label="Image URL (optional)"
            placeholder="https://example.com/artist.jpg"
            {...form.getInputProps('imageUrl')}
          />

          <Button type="submit" mt="xs" leftSection={<IconPlus size={16} />} loading={createArtist.isPending}>
            Create artist
          </Button>
        </Stack>
      </form>
    </Card>
  )
}
