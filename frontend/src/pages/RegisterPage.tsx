import { useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import {
  Alert,
  Anchor,
  Button,
  PasswordInput,
  SegmentedControl,
  Stack,
  Text,
  TextInput,
} from '@mantine/core'
import { hasLength, isEmail, matchesField, useForm } from '@mantine/form'
import { notifications } from '@mantine/notifications'
import { IconAlertTriangle, IconUserPlus } from '@tabler/icons-react'
import { getErrorMessage } from '../api'
import { AuthCard } from '../components/auth/AuthCard'
import { ROUTES } from '../config/routes'
import { useAuth } from '../context'
import { resolvePostAuthDestination } from '../lib/redirect'
import type { UserRole } from '../types'

type SelfRegistrationRole = Extract<UserRole, 'Fan' | 'Promoter'>

interface RegisterFormValues {
  fullName: string
  email: string
  password: string
  confirmPassword: string
  role: SelfRegistrationRole
}

const ROLE_OPTIONS: { value: SelfRegistrationRole; label: string }[] = [
  { value: 'Fan', label: 'Fan — buy tickets' },
  { value: 'Promoter', label: 'Promoter — sell events' },
]

export function RegisterPage() {
  const { register } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [submitError, setSubmitError] = useState<string | null>(null)

  const form = useForm<RegisterFormValues>({
    mode: 'controlled',
    initialValues: { fullName: '', email: '', password: '', confirmPassword: '', role: 'Fan' },
    validate: {
      fullName: hasLength({ min: 2, max: 200 }, 'Full name must be between 2 and 200 characters'),
      email: isEmail('Enter a valid email address'),
      password: hasLength({ min: 8, max: 100 }, 'Password must be between 8 and 100 characters'),
      confirmPassword: matchesField('password', 'Passwords do not match'),
    },
  })

  const handleSubmit = async ({ fullName, email, password, role }: RegisterFormValues) => {
    setSubmitError(null)
    try {
      const user = await register({ fullName: fullName.trim(), email: email.trim(), password, role })
      notifications.show({
        color: 'green',
        title: 'Account created',
        message: `Welcome to StagePass, ${user.fullName}!`,
      })
      const destination = resolvePostAuthDestination(location.state, ROUTES.HOME)
      navigate(destination.to, { replace: true, state: destination.state })
    } catch (error) {
      setSubmitError(getErrorMessage(error))
    }
  }

  return (
    <AuthCard
      title="Create your account"
      subtitle="Join StagePass to book tickets or publish your concerts"
      footer={
        <Text size="sm" ta="center" c="dimmed">
          Already have an account?{' '}
          <Anchor component={Link} to={ROUTES.LOGIN} state={location.state}>
            Sign in
          </Anchor>
        </Text>
      }
    >
      <form onSubmit={form.onSubmit(handleSubmit)} noValidate>
        <Stack gap="md">
          {submitError && (
            <Alert color="red" variant="light" icon={<IconAlertTriangle size={18} />}>
              {submitError}
            </Alert>
          )}
          <Stack gap={4}>
            <Text size="sm" fw={500}>
              Account type
            </Text>
            <SegmentedControl fullWidth data={ROLE_OPTIONS} {...form.getInputProps('role')} />
          </Stack>
          <TextInput
            label="Full name"
            placeholder="Jane Doe"
            autoComplete="name"
            required
            {...form.getInputProps('fullName')}
          />
          <TextInput
            label="Email"
            placeholder="you@example.com"
            autoComplete="email"
            required
            {...form.getInputProps('email')}
          />
          <PasswordInput
            label="Password"
            description="At least 8 characters"
            autoComplete="new-password"
            required
            {...form.getInputProps('password')}
          />
          <PasswordInput
            label="Confirm password"
            autoComplete="new-password"
            required
            {...form.getInputProps('confirmPassword')}
          />
          <Button type="submit" fullWidth leftSection={<IconUserPlus size={16} />} loading={form.submitting}>
            Create account
          </Button>
        </Stack>
      </form>
    </AuthCard>
  )
}

export default RegisterPage
