import type { ReactNode } from 'react'
import { Center, Paper, Stack, Text, Title } from '@mantine/core'

export interface AuthCardProps {
  title: string
  subtitle: string
  children: ReactNode
  footer?: ReactNode
}

/** Shared centered card layout for authentication pages. */
export function AuthCard({ title, subtitle, children, footer }: AuthCardProps) {
  return (
    <Center mih="70vh">
      <Paper withBorder shadow="md" radius="lg" p="xl" w="100%" maw={440}>
        <Stack gap="lg">
          <Stack gap={4} ta="center">
            <Title order={2}>{title}</Title>
            <Text c="dimmed" size="sm">
              {subtitle}
            </Text>
          </Stack>
          {children}
          {footer}
        </Stack>
      </Paper>
    </Center>
  )
}
