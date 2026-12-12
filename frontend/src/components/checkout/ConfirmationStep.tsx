import { Link } from 'react-router-dom'
import { Button, Center, Group, Paper, Stack, Text, ThemeIcon, Title } from '@mantine/core'
import { IconCircleCheck, IconTicket } from '@tabler/icons-react'
import { ROUTES } from '../../config/routes'
import { formatCurrency } from '../../lib/formatters'
import type { ReservationDto } from '../../types/models'

export function ConfirmationStep({ reservation }: { reservation: ReservationDto }) {
  return (
    <Center py="lg">
      <Stack align="center" gap="md" ta="center" maw={460}>
        <ThemeIcon size={72} radius="xl" color="green" variant="light">
          <IconCircleCheck size={44} />
        </ThemeIcon>
        <Title order={2}>Your tickets are confirmed!</Title>
        <Text c="dimmed">
          Show this code at the venue entrance. You can find all your tickets in “My Tickets”.
        </Text>
        <Paper withBorder radius="lg" p="lg" w="100%" style={{ borderStyle: 'dashed' }}>
          <Text size="xs" tt="uppercase" c="dimmed" fw={700}>
            Ticket code
          </Text>
          <Text ff="monospace" fz={28} fw={800} c="var(--mantine-primary-color-filled)">
            {reservation.ticketCode}
          </Text>
          <Group justify="center" gap="lg" mt="xs">
            <Text size="sm">
              {reservation.quantity} × {reservation.zoneName ?? 'Ticket'}
            </Text>
            <Text size="sm" fw={700}>
              {formatCurrency(reservation.totalPrice)}
            </Text>
          </Group>
        </Paper>
        <Group>
          <Button component={Link} to={ROUTES.MY_TICKETS} leftSection={<IconTicket size={16} />}>
            Go to my tickets
          </Button>
          <Button component={Link} to={ROUTES.HOME} variant="default">
            Browse more concerts
          </Button>
        </Group>
      </Stack>
    </Center>
  )
}
