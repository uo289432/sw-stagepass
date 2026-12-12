import { useState } from 'react'
import {
  Alert,
  Button,
  Card,
  Group,
  NumberInput,
  Progress,
  Radio,
  Stack,
  Text,
  Title,
  UnstyledButton,
} from '@mantine/core'
import { IconInfoCircle, IconShoppingCart } from '@tabler/icons-react'
import { getAvailabilityMetrics } from '../../lib/availability'
import { formatCurrency, formatInteger } from '../../lib/formatters'
import type { TicketZoneDto } from '../../types'

const MIN_TICKETS_PER_ORDER = 1
const MAX_TICKETS_PER_ORDER = 10

export interface TicketSelection {
  zone: TicketZoneDto
  quantity: number
}

export interface TicketSelectorProps {
  zones: TicketZoneDto[]
  disabledReason?: string
  onContinue: (selection: TicketSelection) => void
}

function ZoneOption({ zone, selected, onSelect }: { zone: TicketZoneDto; selected: boolean; onSelect: () => void }) {
  const availability = getAvailabilityMetrics(zone.availableSeats, zone.totalSeats)

  return (
    <UnstyledButton
      onClick={onSelect}
      disabled={availability.isSoldOut}
      aria-pressed={selected}
      style={{
        border: `1px solid ${selected ? 'var(--mantine-primary-color-filled)' : 'var(--mantine-color-default-border)'}`,
        borderRadius: 'var(--mantine-radius-md)',
        padding: 'var(--mantine-spacing-sm)',
        opacity: availability.isSoldOut ? 0.55 : 1,
        cursor: availability.isSoldOut ? 'not-allowed' : 'pointer',
      }}
    >
      <Group justify="space-between" wrap="nowrap" mb={6}>
        <Group gap="xs" wrap="nowrap">
          <Radio checked={selected} readOnly tabIndex={-1} disabled={availability.isSoldOut} aria-hidden />
          <Text fw={600}>{zone.name}</Text>
        </Group>
        <Text fw={700}>{formatCurrency(zone.price)}</Text>
      </Group>
      <Progress value={availability.percentage} size="xs" radius="xl" color={availability.color} />
      <Text size="xs" c="dimmed" mt={4}>
        {availability.isSoldOut
          ? 'Sold out'
          : `${formatInteger(zone.availableSeats)} of ${formatInteger(zone.totalSeats)} available`}
      </Text>
    </UnstyledButton>
  )
}

export function TicketSelector({ zones, disabledReason, onContinue }: TicketSelectorProps) {
  const [selectedZoneId, setSelectedZoneId] = useState<string | null>(null)
  const [quantity, setQuantity] = useState(MIN_TICKETS_PER_ORDER)

  const selectedZone = zones.find((zone) => zone.id === selectedZoneId) ?? null
  const maxQuantity = Math.min(MAX_TICKETS_PER_ORDER, selectedZone?.availableSeats ?? MAX_TICKETS_PER_ORDER)
  const safeQuantity = Math.min(Math.max(quantity, MIN_TICKETS_PER_ORDER), Math.max(maxQuantity, MIN_TICKETS_PER_ORDER))
  const total = selectedZone ? selectedZone.price * safeQuantity : 0

  const handleContinue = () => {
    if (selectedZone) onContinue({ zone: selectedZone, quantity: safeQuantity })
  }

  return (
    <Card withBorder radius="lg" padding="lg" shadow="sm">
      <Stack gap="md">
        <Title order={4}>Select your tickets</Title>

        {disabledReason && (
          <Alert variant="light" color="orange" icon={<IconInfoCircle size={16} />}>
            {disabledReason}
          </Alert>
        )}

        {zones.length === 0 ? (
          <Text c="dimmed" size="sm">
            Ticket zones have not been published for this concert yet.
          </Text>
        ) : (
          <Stack gap="xs">
            {zones.map((zone) => (
              <ZoneOption
                key={zone.id}
                zone={zone}
                selected={zone.id === selectedZoneId}
                onSelect={() => setSelectedZoneId(zone.id)}
              />
            ))}
          </Stack>
        )}

        <NumberInput
          label="Quantity"
          description={`Between ${MIN_TICKETS_PER_ORDER} and ${MAX_TICKETS_PER_ORDER} tickets per order`}
          min={MIN_TICKETS_PER_ORDER}
          max={maxQuantity}
          value={safeQuantity}
          onChange={(value) => setQuantity(typeof value === 'number' ? value : MIN_TICKETS_PER_ORDER)}
          allowDecimal={false}
          allowNegative={false}
          clampBehavior="strict"
          disabled={!selectedZone || Boolean(disabledReason)}
        />

        <Group justify="space-between">
          <Text c="dimmed">Total</Text>
          <Text fw={800} size="xl">
            {formatCurrency(total)}
          </Text>
        </Group>

        <Button
          size="md"
          leftSection={<IconShoppingCart size={18} />}
          disabled={!selectedZone || Boolean(disabledReason)}
          onClick={handleContinue}
        >
          Continue to checkout
        </Button>
      </Stack>
    </Card>
  )
}
