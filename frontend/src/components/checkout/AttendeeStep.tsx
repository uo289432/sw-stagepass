import { Button, Checkbox, Group, Stack, TextInput } from '@mantine/core'
import { hasLength, isEmail, useForm } from '@mantine/form'
import { IconArrowRight } from '@tabler/icons-react'
import { validatePhoneNumber } from '../../lib/validators'

export interface AttendeeDetails {
  fullName: string
  email: string
  phone: string
  acceptTerms: boolean
}

export interface AttendeeStepProps {
  initialValues: AttendeeDetails
  onSubmit: (values: AttendeeDetails) => void
}

export function AttendeeStep({ initialValues, onSubmit }: AttendeeStepProps) {
  const form = useForm<AttendeeDetails>({
    mode: 'controlled',
    initialValues,
    validate: {
      fullName: hasLength({ min: 2 }, 'Enter the attendee full name'),
      email: isEmail('Enter a valid email address'),
      phone: validatePhoneNumber(),
      acceptTerms: (value) => (value ? null : 'You must accept the terms and conditions'),
    },
  })

  return (
    <form onSubmit={form.onSubmit(onSubmit)} noValidate>
      <Stack gap="md">
        <TextInput label="Full name" autoComplete="name" required {...form.getInputProps('fullName')} />
        <TextInput
          label="Email"
          description="Your tickets will be linked to this address"
          autoComplete="email"
          required
          {...form.getInputProps('email')}
        />
        <TextInput
          label="Phone number"
          placeholder="+34 600 123 456"
          autoComplete="tel"
          required
          {...form.getInputProps('phone')}
        />
        <Checkbox
          label="I accept the terms and conditions and the ticket cancellation policy"
          {...form.getInputProps('acceptTerms', { type: 'checkbox' })}
        />
        <Group justify="flex-end">
          <Button type="submit" rightSection={<IconArrowRight size={16} />}>
            Continue to payment
          </Button>
        </Group>
      </Stack>
    </form>
  )
}
