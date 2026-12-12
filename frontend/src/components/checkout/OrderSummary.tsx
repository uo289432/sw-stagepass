import { Card, Divider, Group, Stack, Text, Title } from '@mantine/core'
import { IconCalendarEvent, IconMapPin, IconTicket } from '@tabler/icons-react'
import { formatCurrency, formatDateTime } from '../../lib/formatters'
import type { CheckoutState } from '../../types'

function SummaryRow({ label, value }: { label: string; value: string }) {
  return (
    <Group justify="space-between" wrap="nowrap">
      <Text size="sm" c="dimmed">
        {label}
      </Text>
      <Text size="sm" fw={500} ta="right">
        {value}
      </Text>
    </Group>
  )
}

export function OrderSummary({ concert, zone, quantity }: CheckoutState) {
  const total = zone.price * quantity

  return (
    <Card withBorder radius="lg" padding="lg" shadow="sm">
      <Stack gap="sm">
        <Title order={4}>Order summary</Title>
        <Stack gap={4}>
          <Text fw={700}>{concert.title}</Text>
          <Text size="sm" c="dimmed">
            {concert.artistName}
          </Text>
        </Stack>
        <Group gap={6} wrap="nowrap">
          <IconCalendarEvent size={16} />
          <Text size="sm">{formatDateTime(concert.dateUtc)}</Text>
        </Group>
        <Group gap={6} wrap="nowrap">
          <IconMapPin size={16} />
          <Text size="sm">
            {concert.venueName}, {concert.venueCity}
          </Text>
        </Group>
        <Divider />
        <Group gap={6}>
          <IconTicket size={16} />
          <Text size="sm" fw={600}>
            {zone.name}
          </Text>
        </Group>
        <SummaryRow label="Price per ticket" value={formatCurrency(zone.price)} />
        <SummaryRow label="Quantity" value={`× ${quantity}`} />
        <Divider />
        <Group justify="space-between">
          <Text fw={600}>Total</Text>
          <Text fw={800} size="xl">
            {formatCurrency(total)}
          </Text>
        </Group>
      </Stack>
    </Card>
  )
}
