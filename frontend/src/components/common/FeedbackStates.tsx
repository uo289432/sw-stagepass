import type { ReactNode } from 'react'
import { Alert, Button, Center, Loader, Stack, Text } from '@mantine/core'
import { IconAlertTriangle, IconRefresh } from '@tabler/icons-react'
import { getErrorMessage, isApiError } from '../../api'

export function PageLoader({ label = 'Loading...' }: { label?: string }) {
  return (
    <Center mih="40vh">
      <Stack align="center" gap="sm">
        <Loader />
        <Text c="dimmed" size="sm">
          {label}
        </Text>
      </Stack>
    </Center>
  )
}

export interface ErrorStateProps {
  error: unknown
  onRetry?: () => void
  action?: ReactNode
}

export function ErrorState({ error, onRetry, action }: ErrorStateProps) {
  const title = isApiError(error) ? error.title : 'Something went wrong'
  return (
    <Alert color="red" variant="light" title={title} icon={<IconAlertTriangle size={18} />}>
      <Stack gap="sm" align="flex-start">
        <Text size="sm">{getErrorMessage(error)}</Text>
        {onRetry && (
          <Button
            size="xs"
            variant="light"
            color="red"
            leftSection={<IconRefresh size={14} />}
            onClick={onRetry}
          >
            Try again
          </Button>
        )}
        {action}
      </Stack>
    </Alert>
  )
}

export interface EmptyStateProps {
  icon: ReactNode
  title: string
  description?: string
  action?: ReactNode
}

export function EmptyState({ icon, title, description, action }: EmptyStateProps) {
  return (
    <Center mih="30vh">
      <Stack align="center" gap="xs" ta="center" maw={420}>
        {icon}
        <Text fw={600} size="lg">
          {title}
        </Text>
        {description && <Text c="dimmed">{description}</Text>}
        {action}
      </Stack>
    </Center>
  )
}
