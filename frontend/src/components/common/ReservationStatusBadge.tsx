import { Badge, type BadgeProps } from '@mantine/core'
import type { ReservationStatus } from '../../types'

const STATUS_COLOR: Record<ReservationStatus, string> = {
  Confirmed: 'green',
  Cancelled: 'gray',
}

export interface ReservationStatusBadgeProps extends Omit<BadgeProps, 'color' | 'children'> {
  status: ReservationStatus
}

export function ReservationStatusBadge({
  status,
  variant = 'light',
  ...rest
}: ReservationStatusBadgeProps) {
  return (
    <Badge color={STATUS_COLOR[status]} variant={variant} {...rest}>
      {status}
    </Badge>
  )
}
