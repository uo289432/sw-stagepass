import { isFutureLocalDateTime } from './formatters'

const PHONE_PATTERN = /^\+?[0-9\s-]{9,15}$/
const HTTP_URL_PATTERN = /^https?:\/\/.+/i

export function validatePositiveInteger(label: string, max?: number) {
  return (value: unknown): string | null => {
    if (typeof value !== 'number' || !Number.isInteger(value) || value < 1) {
      return `${label} must be a positive whole number`
    }
    if (max !== undefined && value > max) {
      return `${label} must not exceed ${max}`
    }
    return null
  }
}

export function validateNonNegativeInteger(label: string, allowEmpty = false) {
  return (value: unknown): string | null => {
    if (allowEmpty && (value === '' || value === undefined || value === null)) {
      return null
    }
    return typeof value === 'number' && Number.isInteger(value) && value >= 0
      ? null
      : `${label} must be a non-negative whole number`
  }
}

export function validateNumberInRange(label: string, min: number, max: number) {
  return (value: unknown): string | null =>
    typeof value === 'number' && Number.isFinite(value) && value >= min && value <= max
      ? null
      : `${label} must be between ${min} and ${max}`
}

export function validateOptionalHttpUrl(message = 'Enter a valid http(s) image URL') {
  return (value: string): string | null => {
    const trimmed = value.trim()
    if (!trimmed) return null
    return HTTP_URL_PATTERN.test(trimmed) ? null : message
  }
}

export function validatePhoneNumber(message = 'Enter a valid phone number (9-15 digits)') {
  return (value: string): string | null => (PHONE_PATTERN.test(value) ? null : message)
}

export function validateFutureDateTime(message = 'Date and time must be in the future') {
  return (value: string): string | null => (isFutureLocalDateTime(value) ? null : message)
}
