const UNAUTHORIZED_EVENT_NAME = 'stagepass:unauthorized'

/**
 * Decoupled event channel to notify token expiration or rejection (401)
 * from the HTTP/GraphQL layer to AuthContext without circular dependencies.
 */
export const authEvents = {
  emitUnauthorized(): void {
    window.dispatchEvent(new CustomEvent(UNAUTHORIZED_EVENT_NAME))
  },

  onUnauthorized(listener: () => void): () => void {
    window.addEventListener(UNAUTHORIZED_EVENT_NAME, listener)
    return () => window.removeEventListener(UNAUTHORIZED_EVENT_NAME, listener)
  },
}
