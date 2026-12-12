const CARD_NUMBER_DIGITS = 16
const CVV_DIGITS = 3

function digitsOnly(value: string): string {
  return value.replace(/\D/g, '')
}

/** Formats raw digits into "XXXX XXXX XXXX XXXX". */
export function formatCardNumber(value: string): string {
  return digitsOnly(value)
    .slice(0, CARD_NUMBER_DIGITS)
    .replace(/(\d{4})(?=\d)/g, '$1 ')
}

/** Formats raw digits into "MM/YY". */
export function formatCardExpiry(value: string): string {
  const digits = digitsOnly(value).slice(0, 4)
  return digits.length > 2 ? `${digits.slice(0, 2)}/${digits.slice(2)}` : digits
}

export function formatCvv(value: string): string {
  return digitsOnly(value).slice(0, CVV_DIGITS)
}

export function isValidCardNumber(value: string): boolean {
  return digitsOnly(value).length === CARD_NUMBER_DIGITS
}

export function isValidCvv(value: string): boolean {
  return new RegExp(`^\\d{${CVV_DIGITS}}$`).test(value)
}

/** Validates "MM/YY" format and verifies the card has not expired. */
export function isValidCardExpiry(value: string, now: Date = new Date()): boolean {
  const match = /^(0[1-9]|1[0-2])\/(\d{2})$/.exec(value)
  if (!match) return false
  const month = Number(match[1])
  const year = 2000 + Number(match[2])
  const lastValidMoment = new Date(year, month, 0, 23, 59, 59)
  return lastValidMoment >= now
}
