import { useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { Alert, Anchor, Button, PasswordInput, Stack, Text, TextInput } from '@mantine/core'
import { isEmail, isNotEmpty, useForm } from '@mantine/form'
import { notifications } from '@mantine/notifications'
import { IconAlertTriangle, IconLogin } from '@tabler/icons-react'
import { getErrorMessage } from '../api'
import { AuthCard } from '../components/auth/AuthCard'
import { ROUTES } from '../config/routes'
import { useAuth } from '../context'
import { resolvePostAuthDestination } from '../lib/redirect'
import type { LoginRequest } from '../types'

export function LoginPage() {
  const { login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [submitError, setSubmitError] = useState<string | null>(null)

  const form = useForm<LoginRequest>({
    mode: 'controlled',
    initialValues: { email: '', password: '' },
    validate: {
      email: isEmail('Enter a valid email address'),
      password: isNotEmpty('Password is required'),
    },
  })

  const handleSubmit = async (values: LoginRequest) => {
    setSubmitError(null)
    try {
      const user = await login({ email: values.email.trim(), password: values.password })
      notifications.show({
        color: 'green',
        title: 'Welcome back',
        message: `Signed in as ${user.fullName}`,
      })
      const destination = resolvePostAuthDestination(location.state, ROUTES.HOME)
      navigate(destination.to, { replace: true, state: destination.state })
    } catch (error) {
      setSubmitError(getErrorMessage(error))
    }
  }

  return (
    <AuthCard
      title="Sign in to StagePass"
      subtitle="Access your tickets and manage your events"
      footer={
        <Text size="sm" ta="center" c="dimmed">
          Don&apos;t have an account?{' '}
          <Anchor component={Link} to={ROUTES.REGISTER} state={location.state}>
            Create one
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
          <TextInput
            label="Email"
            placeholder="you@example.com"
            autoComplete="email"
            required
            {...form.getInputProps('email')}
          />
          <PasswordInput
            label="Password"
            placeholder="Your password"
            autoComplete="current-password"
            required
            {...form.getInputProps('password')}
          />
          <Button type="submit" fullWidth leftSection={<IconLogin size={16} />} loading={form.submitting}>
            Sign in
          </Button>
        </Stack>
      </form>
    </AuthCard>
  )
}

export default LoginPage
