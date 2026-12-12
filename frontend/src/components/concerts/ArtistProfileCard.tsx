import {
  ActionIcon,
  Alert,
  Anchor,
  Avatar,
  Badge,
  Button,
  Card,
  Group,
  Image,
  Paper,
  SimpleGrid,
  Stack,
  Text,
  ThemeIcon,
  Title,
} from '@mantine/core'
import {
  IconBrandDeezer,
  IconDisc,
  IconInfoCircle,
  IconMicrophone2,
  IconPlayerPauseFilled,
  IconPlayerPlayFilled,
  IconUsers,
  IconWorld,
} from '@tabler/icons-react'
import { useAudioPreview } from '../../hooks'
import { extractYear, formatCompactNumber, formatDuration } from '../../lib/formatters'
import type { ArtistAlbumDto, ArtistDto, ArtistTrackDto } from '../../types'

const MAX_ALBUMS = 4
const MAX_TRACKS = 3

function AlbumGrid({ albums }: { albums: ArtistAlbumDto[] }) {
  return (
    <Stack gap="xs">
      <Group gap={6}>
        <IconDisc size={18} />
        <Text fw={600}>Featured albums</Text>
      </Group>
      <SimpleGrid cols={{ base: 2, sm: 4 }} spacing="sm">
        {albums.slice(0, MAX_ALBUMS).map((album) => (
          <Stack key={`${album.title}-${album.releaseDate ?? ''}`} gap={4}>
            {album.coverUrl ? (
              <Image src={album.coverUrl} alt={album.title} radius="md" style={{ aspectRatio: '1 / 1' }} />
            ) : (
              <Paper radius="md" bg="var(--mantine-color-default-hover)" style={{ aspectRatio: '1 / 1' }} />
            )}
            <Text size="xs" fw={500} lineClamp={1} title={album.title}>
              {album.title}
            </Text>
            {extractYear(album.releaseDate) && (
              <Text size="xs" c="dimmed">
                {extractYear(album.releaseDate)}
              </Text>
            )}
          </Stack>
        ))}
      </SimpleGrid>
    </Stack>
  )
}

function TopTracksList({ artistName, tracks }: { artistName: string; tracks: ArtistTrackDto[] }) {
  const { playingKey, loadingKey, toggle } = useAudioPreview()

  return (
    <Stack gap="xs">
      <Group gap={6}>
        <IconPlayerPlayFilled size={16} />
        <Text fw={600}>Listen to a preview</Text>
      </Group>
      {tracks.slice(0, MAX_TRACKS).map((track, index) => {
        const trackKey = `${track.title}-${index}`
        const isPlaying = playingKey === trackKey
        const isLoading = loadingKey === trackKey
        return (
          <Paper key={trackKey} withBorder radius="md" p="xs">
            <Group justify="space-between" wrap="nowrap">
              <Group gap="sm" wrap="nowrap" style={{ minWidth: 0 }}>
                <ActionIcon
                  variant={isPlaying ? 'filled' : 'light'}
                  radius="xl"
                  size="lg"
                  loading={isLoading}
                  disabled={!track.previewUrl}
                  onClick={() =>
                    void toggle({
                      key: trackKey,
                      artistName,
                      title: track.title,
                      fallbackUrl: track.previewUrl,
                    })
                  }
                  aria-label={isPlaying ? `Pause ${track.title}` : `Play ${track.title}`}
                >
                  {isPlaying ? <IconPlayerPauseFilled size={16} /> : <IconPlayerPlayFilled size={16} />}
                </ActionIcon>
                <Text size="sm" fw={500} truncate>
                  {track.title}
                </Text>
              </Group>
              <Text size="xs" c="dimmed">
                {formatDuration(track.durationSeconds)}
              </Text>
            </Group>
          </Paper>
        )
      })}
    </Stack>
  )
}

export function ArtistProfileCard({ artist }: { artist: ArtistDto }) {
  const externalInfo = artist.externalInfo
  const pictureUrl = externalInfo?.pictureUrl ?? artist.imageUrl
  const isFallback = externalInfo?.source === 'Fallback'
  const albums = externalInfo?.topAlbums ?? []
  const tracks = externalInfo?.topTracks ?? []

  return (
    <Card withBorder radius="lg" padding="lg" shadow="sm">
      <Stack gap="lg">
        <Group align="flex-start" wrap="nowrap" gap="lg">
          {pictureUrl ? (
            <Avatar src={pictureUrl} alt={artist.name} size={120} radius="lg" />
          ) : (
            <ThemeIcon size={120} radius="lg" variant="gradient">
              <IconMicrophone2 size={56} />
            </ThemeIcon>
          )}
          <Stack gap={6} style={{ minWidth: 0 }}>
            <Text size="xs" tt="uppercase" fw={700} c="dimmed">
              About the artist
            </Text>
            <Title order={3}>{artist.name}</Title>
            <Group gap="xs">
              <Badge variant="light">{artist.genre}</Badge>
              <Badge variant="light" color="gray" leftSection={<IconWorld size={12} />}>
                {artist.country}
              </Badge>
              {externalInfo?.fansCount != null && (
                <Badge variant="light" color="violet" leftSection={<IconUsers size={12} />}>
                  {formatCompactNumber(externalInfo.fansCount)} fans
                </Badge>
              )}
            </Group>
            {externalInfo?.deezerUrl && (
              <Button
                component="a"
                href={externalInfo.deezerUrl}
                target="_blank"
                rel="noopener noreferrer"
                size="xs"
                variant="default"
                leftSection={<IconBrandDeezer size={14} />}
                w="fit-content"
              >
                Open on Deezer
              </Button>
            )}
          </Stack>
        </Group>

        <Text size="sm" style={{ whiteSpace: 'pre-line' }}>
          {artist.bio}
        </Text>

        {isFallback && (
          <Alert variant="light" color="gray" icon={<IconInfoCircle size={16} />} p="xs">
            <Text size="xs">
              Music metadata is temporarily unavailable. Showing information from our catalog only.
            </Text>
          </Alert>
        )}

        {albums.length > 0 && <AlbumGrid albums={albums} />}
        {tracks.length > 0 && <TopTracksList artistName={artist.name} tracks={tracks} />}

        {externalInfo?.source === 'Deezer' && (
          <Text size="xs" c="dimmed" ta="right">
            Music data provided by{' '}
            <Anchor href="https://www.deezer.com" target="_blank" rel="noopener noreferrer" size="xs">
              Deezer
            </Anchor>
          </Text>
        )}
      </Stack>
    </Card>
  )
}
