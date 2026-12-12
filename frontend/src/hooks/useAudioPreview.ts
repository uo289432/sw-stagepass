import { useCallback, useEffect, useRef, useState } from 'react'
import { fetchFreshDeezerPreviewUrl } from '../lib/deezerJsonp'

export interface PlayableTrack {
  key: string
  artistName: string
  title: string
  fallbackUrl: string | null
}

/**
 * Controls a single shared <audio> element so only one 30s preview track plays at a time.
 * Requests a fresh signed preview URL from Deezer via JSONP right before playing.
 */
export function useAudioPreview() {
  const audioRef = useRef<HTMLAudioElement | null>(null)
  const activeKeyRef = useRef<string | null>(null)
  const [playingKey, setPlayingKey] = useState<string | null>(null)
  const [loadingKey, setLoadingKey] = useState<string | null>(null)

  useEffect(() => {
    const audio = new Audio()
    audio.preload = 'none'
    audio.setAttribute('referrerpolicy', 'no-referrer')

    const handleEnded = () => {
      activeKeyRef.current = null
      setPlayingKey(null)
    }
    const handlePause = () => {
      if (audio.ended) return
      activeKeyRef.current = null
      setPlayingKey(null)
    }

    audio.addEventListener('ended', handleEnded)
    audio.addEventListener('pause', handlePause)
    audioRef.current = audio

    return () => {
      audio.pause()
      audio.removeEventListener('ended', handleEnded)
      audio.removeEventListener('pause', handlePause)
      audio.src = ''
      audioRef.current = null
    }
  }, [])

  const toggle = useCallback(async ({ key, artistName, title, fallbackUrl }: PlayableTrack) => {
    const audio = audioRef.current
    if (!audio) return

    if (activeKeyRef.current === key) {
      audio.pause()
      activeKeyRef.current = null
      setPlayingKey(null)
      return
    }

    audio.pause()
    activeKeyRef.current = key
    setPlayingKey(null)
    setLoadingKey(key)

    const freshUrl = await fetchFreshDeezerPreviewUrl(artistName, title)
    const targetUrl = freshUrl ?? fallbackUrl

    // Abort if the user switched tracks or paused while the JSONP request was in flight.
    if (activeKeyRef.current !== key) {
      setLoadingKey((current) => (current === key ? null : current))
      return
    }

    setLoadingKey(null)

    if (!targetUrl) {
      activeKeyRef.current = null
      return
    }

    audio.src = targetUrl
    audio
      .play()
      .then(() => {
        if (activeKeyRef.current === key) {
          setPlayingKey(key)
        }
      })
      .catch(() => {
        if (activeKeyRef.current === key) {
          activeKeyRef.current = null
          setPlayingKey(null)
        }
      })
  }, [])

  return { playingKey, loadingKey, toggle }
}
