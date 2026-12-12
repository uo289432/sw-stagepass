import { useNavigate } from 'react-router-dom'
import { Button, Center, Group, Paper, Stack, Text, ThemeIcon, Title } from '@mantine/core'
import { IconArrowLeft, IconHome, IconLock } from '@tabler/icons-react'
import { ROUTES } from '../../config/routes'
import type { UserRole } from '../../types'

export interface AccessDeniedStateProps {
  requiredRoles?: UserRole[]
}

export function AccessDeniedState({ requiredRoles }: AccessDeniedStateProps) {
  const navigate = useNavigate()

  return (
    <Center mih="60vh">
      <Paper withBorder radius="lg" p="xl" shadow="md" maw={480} w="100%">
        <Stack align="center" gap="md" ta="center">
          <ThemeIcon size={72} radius="xl" variant="light" color="red">
            <IconLock size={40} />
          </ThemeIcon>
          <Text
            fw={900}
            fz={56}
            lh={1}
            variant="gradient"
            gradient={{ from: 'red', to: 'violet', deg: 135 }}
          >
            403
          </Text>
          <Title order={2}>Access Denied</Title>
          <Text c="dimmed">
            You do not have sufficient permissions to access this page.
            {requiredRoles && requiredRoles.length > 0
              ? ` Required role: ${requiredRoles.join(' or ')}.`
              : ''}
          </Text>
          <Group>
            <Button
              variant="default"
              leftSection={<IconArrowLeft size={16} />}
              onClick={() => navigate(-1)}
            >
              Go back
            </Button>
            <Button
              leftSection={<IconHome size={16} />}
              onClick={() => navigate(ROUTES.HOME)}
            >
              Back to concerts
            </Button>
          </Group>
        </Stack>
      </Paper>
    </Center>
  )
}
