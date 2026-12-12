const DEEZER_JSONP_TIMEOUT_MS = 5000

interface DeezerTrackSearchResponse {
  data?: Array<{ preview?: string }>
}

/**
 * Fetches a fresh 30-second MP3 preview URL directly from Deezer's public JSONP endpoint
 * so playback never relies on expired signed URLs from long-lived backend caches.
 */
export function fetchFreshDeezerPreviewUrl(
  artistName: string,
  trackTitle: string,
): Promise<string | null> {
  return new Promise((resolve) => {
    const callbackName = `__deezerPreview_${Date.now()}_${Math.random().toString(36).slice(2, 8)}`
    const script = document.createElement('script')
    const query = `artist:"${artistName}" track:"${trackTitle}"`
    const url = `https://api.deezer.com/search/track?q=${encodeURIComponent(query)}&limit=1&output=jsonp&callback=${callbackName}`

    let settled = false
    const globalScope = window as unknown as Record<string, unknown>

    const cleanup = () => {
      window.clearTimeout(timeoutId)
      delete globalScope[callbackName]
      script.remove()
    }

    const finish = (previewUrl: string | null) => {
      if (settled) return
      settled = true
      cleanup()
      resolve(previewUrl)
    }

    const timeoutId = window.setTimeout(() => finish(null), DEEZER_JSONP_TIMEOUT_MS)

    globalScope[callbackName] = (payload: DeezerTrackSearchResponse) => {
      const preview = payload?.data?.[0]?.preview
      finish(typeof preview === 'string' && preview.length > 0 ? preview : null)
    }

    script.src = url
    script.async = true
    script.referrerPolicy = 'no-referrer'
    script.onerror = () => finish(null)
    document.head.appendChild(script)
  })
}
