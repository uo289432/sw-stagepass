import type { Location } from 'react-router-dom'
import type { CheckoutState } from '../types'

/** Router state used to return the user to the intended page after signing in. */
export interface RedirectState {
  from?: Pick<Location, 'pathname'> & { search?: string }
  checkout?: CheckoutState
}

export function resolvePostAuthDestination(
  state: unknown,
  fallback: string,
): { to: string; state?: CheckoutState } {
  const redirect = state as RedirectState | null
  if (redirect?.from?.pathname) {
    return {
      to: `${redirect.from.pathname}${redirect.from.search ?? ''}`,
      state: redirect.checkout,
    }
  }
  return { to: fallback }
}
