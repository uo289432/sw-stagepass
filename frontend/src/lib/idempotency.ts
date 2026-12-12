const MAX_IDEMPOTENCY_KEY_LENGTH = 200

/**
 * Generates a unique idempotency key (UUID v4) compliant with the
 * max-length constraint (<= 200 chars) of POST /api/reservations.
 */
export function createIdempotencyKey(prefix = 'res'): string {
  const uniquePart =
    typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function'
      ? crypto.randomUUID()
      : `${Date.now()}-${Math.random().toString(36).slice(2, 11)}`

  return `${prefix}-${uniquePart}`.slice(0, MAX_IDEMPOTENCY_KEY_LENGTH)
}
