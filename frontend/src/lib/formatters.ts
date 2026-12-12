const LOCALE = 'en-GB'

const integerFormatter = new Intl.NumberFormat(LOCALE)
const currencyFormatter = new Intl.NumberFormat(LOCALE, { style: 'currency', currency: 'EUR' })
const compactNumberFormatter = new Intl.NumberFormat(LOCALE, {
  notation: 'compact',
  maximumFractionDigits: 1,
})
const dateTimeFormatter = new Intl.DateTimeFormat(LOCALE, {
  weekday: 'short',
  day: '2-digit',
  month: 'short',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
})

export function formatInteger(value: number): string {
  return integerFormatter.format(value)
}

export function formatCurrency(amount: number): string {
  return currencyFormatter.format(amount)
}

export function formatCompactNumber(value: number): string {
  return compactNumberFormatter.format(value)
}

export function formatDateTime(isoDate: string): string {
  return dateTimeFormatter.format(new Date(isoDate))
}

/** Extracts the 4-digit year from full or partial ISO dates (e.g. "2021-05-14" -> "2021"). */
export function extractYear(isoDate: string | null): string | null {
  return isoDate ? isoDate.slice(0, 4) : null
}

export function formatDuration(totalSeconds: number): string {
  const minutes = Math.floor(totalSeconds / 60)
  const seconds = totalSeconds % 60
  return `${minutes}:${String(seconds).padStart(2, '0')}`
}

export function shortenId(id: string): string {
  return id.length > 13 ? `${id.slice(0, 8)}…${id.slice(-4)}` : id
}

/** Converts an ISO UTC string into a local "YYYY-MM-DDTHH:mm" string for datetime-local inputs. */
export function toLocalDateTimeInputValue(isoDate: string): string {
  const date = new Date(isoDate)
  if (Number.isNaN(date.getTime())) return ''
  const pad = (value: number) => String(value).padStart(2, '0')
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`
}

export function localDateTimeInputToIsoUtc(localValue: string): string {
  return new Date(localValue).toISOString()
}

export function isFutureLocalDateTime(localValue: string): boolean {
  if (!localValue) return false
  const timestamp = new Date(localValue).getTime()
  return Number.isFinite(timestamp) && timestamp > Date.now()
}
