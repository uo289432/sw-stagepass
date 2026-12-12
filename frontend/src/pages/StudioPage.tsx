import { useState } from 'react'
import { Stack, Tabs, Text, Title } from '@mantine/core'
import {
  IconCalendarCog,
  IconCalendarPlus,
  IconDatabase,
  IconTicket,
} from '@tabler/icons-react'
import { ConcertsManagementTab } from '../components/studio/ConcertsManagementTab'
import { MasterCatalogTab } from '../components/studio/MasterCatalogTab'
import { PublishConcertTab } from '../components/studio/PublishConcertTab'
import { SupportReservationsTab } from '../components/studio/SupportReservationsTab'
import { useAuth } from '../context'

type StudioTabValue = 'concerts' | 'publish' | 'catalog' | 'reservations'

export function StudioPage() {
  const { isAdmin } = useAuth()
  const [activeTab, setActiveTab] = useState<StudioTabValue>('concerts')

  return (
    <Stack gap="lg">
      <Stack gap={4}>
        <Title order={2}>Studio Panel</Title>
        <Text c="dimmed" size="sm">
          {isAdmin
            ? 'Full platform administration: concerts, ticket zones, master catalog, and support.'
            : 'Manage your published concerts, ticket zones, and upcoming live events.'}
        </Text>
      </Stack>

      <Tabs
        value={activeTab}
        onChange={(value) => setActiveTab((value as StudioTabValue | null) ?? 'concerts')}
        keepMounted={false}
      >
        <Tabs.List>
          <Tabs.Tab value="concerts" leftSection={<IconCalendarCog size={16} />}>
            Concert Management
          </Tabs.Tab>
          <Tabs.Tab value="publish" leftSection={<IconCalendarPlus size={16} />}>
            Publish Concert
          </Tabs.Tab>
          {isAdmin && (
            <Tabs.Tab value="catalog" leftSection={<IconDatabase size={16} />}>
              Master Catalog
            </Tabs.Tab>
          )}
          {isAdmin && (
            <Tabs.Tab value="reservations" leftSection={<IconTicket size={16} />}>
              All Reservations (Support)
            </Tabs.Tab>
          )}
        </Tabs.List>

        <Tabs.Panel value="concerts" pt="lg">
          <ConcertsManagementTab onGoToPublish={() => setActiveTab('publish')} />
        </Tabs.Panel>

        <Tabs.Panel value="publish" pt="lg">
          <PublishConcertTab onPublished={() => setActiveTab('concerts')} />
        </Tabs.Panel>

        {isAdmin && (
          <Tabs.Panel value="catalog" pt="lg">
            <MasterCatalogTab />
          </Tabs.Panel>
        )}

        {isAdmin && (
          <Tabs.Panel value="reservations" pt="lg">
            <SupportReservationsTab />
          </Tabs.Panel>
        )}
      </Tabs>
    </Stack>
  )
}

export default StudioPage
