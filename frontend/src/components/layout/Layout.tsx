import { useMemo } from 'react'
import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import {
  AppShell,
  Avatar,
  Box,
  Burger,
  Button,
  Container,
  Group,
  NavLink as MantineNavLink,
  Stack,
  Text,
} from '@mantine/core'
import { useDisclosure } from '@mantine/hooks'
import {
  IconLayoutDashboard,
  IconLogout,
  IconTicket,
  type Icon,
} from '@tabler/icons-react'
import { ROUTES, type AppRoute } from '../../config/routes'
import { useAuth } from '../../context'
import { BrandLogo } from './BrandLogo'

interface NavigationItem {
  to: AppRoute
  label: string
  icon: Icon
  exact?: boolean
}

function getInitials(fullName: string): string {
  return fullName
    .split(' ')
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0].toUpperCase())
    .join('')
}

export function Layout() {
  const [mobileMenuOpened, { toggle: toggleMobileMenu, close: closeMobileMenu }] = useDisclosure()
  const { user, isAuthenticated, canManageStudio, logout } = useAuth()
  const navigate = useNavigate()

  const navItems = useMemo<NavigationItem[]>(() => {
    const items: NavigationItem[] = []
    if (isAuthenticated) {
      items.push({ to: ROUTES.MY_TICKETS, label: 'My Tickets', icon: IconTicket })
    }
    if (canManageStudio) {
      items.push({ to: ROUTES.STUDIO, label: 'Studio Panel', icon: IconLayoutDashboard })
    }
    return items
  }, [isAuthenticated, canManageStudio])

  const handleLogout = () => {
    logout()
    closeMobileMenu()
    navigate(ROUTES.HOME)
  }

  return (
    <AppShell
      header={{ height: 62 }}
      navbar={{
        width: 260,
        breakpoint: 'sm',
        collapsed: { desktop: true, mobile: !mobileMenuOpened },
      }}
      padding={0}
    >
      <AppShell.Header
        withBorder
        style={{
          backgroundColor: 'var(--sp-chrome-bg)',
          borderBottomColor: 'var(--sp-chrome-border)',
        }}
      >
        <Container size="xl" h="100%">
          <Group h="100%" justify="space-between" wrap="nowrap">
            <Group gap="lg" wrap="nowrap">
              <Group gap="sm" wrap="nowrap">
                <Burger
                  opened={mobileMenuOpened}
                  onClick={toggleMobileMenu}
                  hiddenFrom="sm"
                  size="sm"
                  color="#f8fafc"
                  aria-label="Toggle navigation menu"
                />
                <BrandLogo variant="dark" />
              </Group>

              {navItems.length > 0 && (
                <>
                  <Box
                    visibleFrom="sm"
                    style={{
                      width: 1,
                      height: 18,
                      alignSelf: 'center',
                      backgroundColor: 'rgba(255, 255, 255, 0.18)',
                    }}
                  />
                  <Group gap={6} visibleFrom="sm" component="nav" aria-label="Main navigation">
                    {navItems.map((item) => {
                      const ItemIcon = item.icon
                      return (
                        <NavLink
                          key={item.to}
                          to={item.to}
                          end={item.exact}
                          className={({ isActive }) => (isActive ? 'sp-nav-link active' : 'sp-nav-link')}
                        >
                          <ItemIcon size={16} stroke={1.9} />
                          <span>{item.label}</span>
                        </NavLink>
                      )
                    })}
                  </Group>
                </>
              )}
            </Group>

            <Group gap="sm" wrap="nowrap">
              {user && (
                <Group gap={8} visibleFrom="md" wrap="nowrap">
                  <Avatar size={28} radius="xl" color="indigo" variant="filled">
                    {getInitials(user.fullName)}
                  </Avatar>
                  <Text size="sm" fw={500} c="#f1f5f9" truncate maw={160}>
                    {user.fullName}
                  </Text>
                </Group>
              )}

              {isAuthenticated ? (
                <Button
                  variant="subtle"
                  size="sm"
                  fw={500}
                  className="sp-signout-btn"
                  leftSection={<IconLogout size={15} />}
                  onClick={handleLogout}
                  visibleFrom="xs"
                >
                  Sign out
                </Button>
              ) : (
                <Button
                  component={NavLink}
                  to={ROUTES.LOGIN}
                  size="sm"
                  fw={500}
                  color="indigo"
                  variant="filled"
                  visibleFrom="xs"
                >
                  Sign in
                </Button>
              )}
            </Group>
          </Group>
        </Container>
      </AppShell.Header>

      <AppShell.Navbar p="md">
        <Stack gap="xs">
          {user && (
            <Group gap="xs" mb="sm">
              <Avatar size={28} radius="xl" color="indigo" variant="filled">
                {getInitials(user.fullName)}
              </Avatar>
              <Text size="sm" fw={500}>
                {user.fullName}
              </Text>
            </Group>
          )}

          {navItems.map((item) => {
            const ItemIcon = item.icon
            return (
              <MantineNavLink
                key={item.to}
                component={NavLink}
                to={item.to}
                end={item.exact}
                label={item.label}
                leftSection={<ItemIcon size={17} />}
                onClick={closeMobileMenu}
              />
            )
          })}

          {isAuthenticated ? (
            <Button
              mt="md"
              variant="light"
              color="red"
              fw={500}
              leftSection={<IconLogout size={16} />}
              onClick={handleLogout}
            >
              Sign out
            </Button>
          ) : (
            <Button
              mt="md"
              component={NavLink}
              to={ROUTES.LOGIN}
              color="indigo"
              fw={500}
              onClick={closeMobileMenu}
            >
              Sign in
            </Button>
          )}
        </Stack>
      </AppShell.Navbar>

      <AppShell.Main
        style={{
          display: 'flex',
          flexDirection: 'column',
          minHeight: '100vh',
          backgroundColor: 'var(--sp-canvas-bg)',
        }}
      >
        <Container size="xl" w="100%" py="lg" px="md" style={{ flex: 1 }}>
          <Outlet />
        </Container>

        <Box
          component="footer"
          py="lg"
          style={{
            backgroundColor: 'var(--sp-chrome-bg)',
            borderTop: '1px solid var(--sp-chrome-border)',
          }}
        >
          <Container size="xl" px="md">
            <Group justify="space-between" align="center" wrap="wrap" gap="sm">
              <Group gap="md" wrap="wrap">
                <BrandLogo variant="dark" />
                <Text size="xs" c="#94a3b8">
                  © {new Date().getFullYear()} StagePass. All rights reserved.
                </Text>
              </Group>
              <Group gap="lg">
                <NavLink to={ROUTES.HOME} className="sp-footer-link">
                  Concerts
                </NavLink>
                {isAuthenticated && (
                  <NavLink to={ROUTES.MY_TICKETS} className="sp-footer-link">
                    My Tickets
                  </NavLink>
                )}
                {canManageStudio && (
                  <NavLink to={ROUTES.STUDIO} className="sp-footer-link">
                    Studio Panel
                  </NavLink>
                )}
              </Group>
            </Group>
          </Container>
        </Box>
      </AppShell.Main>
    </AppShell>
  )
}

export default Layout
