import { Card, Paper, createTheme } from '@mantine/core'

export const appTheme = createTheme({
  primaryColor: 'indigo',
  primaryShade: { light: 6, dark: 5 },
  defaultRadius: 'md',
  fontFamily: 'Inter, system-ui, -apple-system, "Segoe UI", Roboto, sans-serif',
  headings: {
    fontFamily: 'Inter, system-ui, -apple-system, "Segoe UI", Roboto, sans-serif',
    fontWeight: '700',
  },
  defaultGradient: { from: 'indigo', to: 'violet', deg: 135 },
  components: {
    Card: Card.extend({
      styles: {
        root: {
          backgroundColor: '#ffffff',
          borderColor: 'var(--sp-card-border)',
        },
      },
    }),
    Paper: Paper.extend({
      styles: {
        root: {
          borderColor: 'var(--sp-card-border)',
        },
      },
    }),
  },
})
