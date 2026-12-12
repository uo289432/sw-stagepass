import { NavLink } from 'react-router-dom'
import { Group, Text, UnstyledButton } from '@mantine/core'
import { ROUTES } from '../../config/routes'

export interface BrandLogoProps {
  /** 'dark' renders light ink for dark header/footer surfaces; 'light' renders dark ink for light surfaces. */
  variant?: 'light' | 'dark'
}

export function BrandLogo({ variant = 'dark' }: BrandLogoProps) {
  const isDarkSurface = variant === 'dark'
  const markColor = isDarkSurface ? '#818cf8' : '#111827'
  const textColor = isDarkSurface ? '#f8fafc' : '#0f172a'

  return (
    <UnstyledButton component={NavLink} to={ROUTES.HOME} aria-label="StagePass - Home">
      <Group gap={8} wrap="nowrap">
        <svg width="22" height="22" viewBox="0 0 24 24" fill="none" aria-hidden="true">
          <path
            fillRule="evenodd"
            clipRule="evenodd"
            d="M4 5C2.89543 5 2 5.89543 2 7V9.5C3.38071 9.5 4.5 10.6193 4.5 12C4.5 13.3807 3.38071 14.5 2 14.5V17C2 18.1046 2.89543 19 4 19H20C21.1046 19 22 18.1046 22 17V14.5C20.6193 14.5 19.5 13.3807 19.5 12C19.5 10.6193 20.6193 9.5 22 9.5V7C22 5.89543 21.1046 5 20 5H4ZM12 9.25C10.4812 9.25 9.25 10.4812 9.25 12C9.25 13.5188 10.4812 14.75 12 14.75C13.5188 14.75 14.75 13.5188 14.75 12C14.75 10.4812 13.5188 9.25 12 9.25Z"
            fill={markColor}
          />
        </svg>
        <Text fw={600} size="lg" lts="-0.02em" style={{ color: textColor }}>
          StagePass
        </Text>
      </Group>
    </UnstyledButton>
  )
}
