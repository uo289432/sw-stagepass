import { Badge, type BadgeProps } from '@mantine/core'
import type { ConcertStatus } from '../../types'

const STATUS_CONFIG: Record<ConcertStatus, { color: string; label: string }> = {
  Published: { color: 'green', label: 'Published' },
  SoldOut: { color: 'orange', label: 'SoldOut' },
  Cancelled: { color: 'red', label: 'Cancelled' },
}

export interface ConcertStatusBadgeProps extends Omit<BadgeProps, 'color' | 'children'> {
  status: ConcertStatus
}

export function ConcertStatusBadge({
  status,
  variant = 'light',
  ...rest
}: ConcertStatusBadgeProps) {
  const { color, label } = STATUS_CONFIG[status]
  return (
    <Badge color={color} variant={variant} {...rest}>
      {label}
    </Badge>
  )
}
