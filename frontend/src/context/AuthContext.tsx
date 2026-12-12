import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { authClient } from '../api/authClient'
import { authEvents } from '../lib/authEvents'
import { sessionStorageAdapter, type StoredSession } from '../lib/sessionStorage'
import type { LoginRequest, RegisterRequest, UserRole } from '../types/models'
import { AuthContext, type AuthContextValue } from './authContextDefinition'

export function AuthContextProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const [session, setSession] = useState<StoredSession>(() => sessionStorageAdapter.read())

  const logout = useCallback(() => {
    sessionStorageAdapter.clear()
    setSession({ token: null, user: null, expiresAt: null })
    queryClient.clear()
  }, [queryClient])

  // Automatically log out when the JWT expires (based on expires_in).
  useEffect(() => {
    if (!session.token || !session.expiresAt) return undefined
    const remainingMs = Math.max(session.expiresAt - Date.now(), 0)
    const timeoutId = window.setTimeout(logout, remainingMs)
    return () => window.clearTimeout(timeoutId)
  }, [session.token, session.expiresAt, logout])

  // Automatically clear session when the backend returns 401 Unauthorized.
  useEffect(() => {
    return authEvents.onUnauthorized(logout)
  }, [logout])

  // Synchronize authentication session state across browser tabs.
  useEffect(() => {
    const handleStorageChange = (event: StorageEvent) => {
      if (sessionStorageAdapter.isSessionKey(event.key)) {
        setSession(sessionStorageAdapter.read())
      }
    }
    window.addEventListener('storage', handleStorageChange)
    return () => window.removeEventListener('storage', handleStorageChange)
  }, [])

  const login = useCallback(
    async (payload: LoginRequest) => {
      const response = await authClient.login(payload)
      const nextSession = sessionStorageAdapter.save(response)
      queryClient.clear()
      setSession(nextSession)
      return response.user
    },
    [queryClient],
  )

  const register = useCallback(
    async (payload: RegisterRequest) => {
      await authClient.register(payload)
      return login({ email: payload.email, password: payload.password })
    },
    [login],
  )

  const value = useMemo<AuthContextValue>(() => {
    const currentRole = session.user?.role
    const hasRole = (...roles: UserRole[]) => Boolean(currentRole && roles.includes(currentRole))

    return {
      user: session.user,
      token: session.token,
      isAuthenticated: Boolean(session.token && session.user),
      isAdmin: currentRole === 'Admin',
      isPromoter: currentRole === 'Promoter',
      canManageStudio: currentRole === 'Admin' || currentRole === 'Promoter',
      hasRole,
      login,
      register,
      logout,
    }
  }, [session, login, register, logout])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
