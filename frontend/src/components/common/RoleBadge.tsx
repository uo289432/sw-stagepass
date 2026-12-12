import { Badge, type BadgeProps } from '@mantine/core'
import type { UserRole } from '../../types'

const ROLE_CONFIG: Record<UserRole, { color: string; label: string }> = {
  Fan: { color: 'teal', label: 'Fan' },
  Promoter: { color: 'violet', label: 'Promoter' },
  Admin: { color: 'red', label: 'Admin' },
}

export interface RoleBadgeProps extends Omit<BadgeProps, 'color' | 'children'> {
  role: UserRole
}

export function RoleBadge({ role, variant = 'light', ...rest }: RoleBadgeProps) {
  const { color, label } = ROLE_CONFIG[role]
  return (
    <Badge color={color} variant={variant} {...rest}>
      {label}
    </Badge>
  )
}
