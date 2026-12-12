import { USER_ROLES, type LoginResponse, type UserDto, type UserRole } from '../types/models'

export const SESSION_STORAGE_KEYS = {
  TOKEN: 'stagepass.token',
  USER: 'stagepass.user',
  EXPIRES_AT: 'stagepass.expiresAt',
} as const

export interface StoredSession {
  token: string | null
  user: UserDto | null
  expiresAt: number | null
}

const EMPTY_SESSION: StoredSession = {
  token: null,
  user: null,
  expiresAt: null,
}

function isUserRole(value: unknown): value is UserRole {
  return typeof value === 'string' && (USER_ROLES as readonly string[]).includes(value)
}

function isValidUserDto(value: unknown): value is UserDto {
  if (typeof value !== 'object' || value === null) return false
  const candidate = value as Record<string, unknown>
  return (
    typeof candidate.id === 'string' &&
    typeof candidate.email === 'string' &&
    typeof candidate.fullName === 'string' &&
    isUserRole(candidate.role)
  )
}

export const sessionStorageAdapter = {
  getToken(): string | null {
    return this.read().token
  },

  read(): StoredSession {
    try {
      const token = localStorage.getItem(SESSION_STORAGE_KEYS.TOKEN)
      const rawUser = localStorage.getItem(SESSION_STORAGE_KEYS.USER)
      const rawExpiresAt = localStorage.getItem(SESSION_STORAGE_KEYS.EXPIRES_AT)
      const expiresAt = rawExpiresAt ? Number(rawExpiresAt) : null

      if (!token || !rawUser) {
        return EMPTY_SESSION
      }

      if (expiresAt !== null && (!Number.isFinite(expiresAt) || Date.now() >= expiresAt)) {
        this.clear()
        return EMPTY_SESSION
      }

      const parsedUser: unknown = JSON.parse(rawUser)
      if (!isValidUserDto(parsedUser)) {
        this.clear()
        return EMPTY_SESSION
      }

      return { token, user: parsedUser, expiresAt }
    } catch {
      this.clear()
      return EMPTY_SESSION
    }
  },

  save(loginResponse: LoginResponse): StoredSession {
    const expiresAt = Date.now() + loginResponse.expires_in * 1000
    localStorage.setItem(SESSION_STORAGE_KEYS.TOKEN, loginResponse.access_token)
    localStorage.setItem(SESSION_STORAGE_KEYS.USER, JSON.stringify(loginResponse.user))
    localStorage.setItem(SESSION_STORAGE_KEYS.EXPIRES_AT, String(expiresAt))

    return {
      token: loginResponse.access_token,
      user: loginResponse.user,
      expiresAt,
    }
  },

  clear(): void {
    localStorage.removeItem(SESSION_STORAGE_KEYS.TOKEN)
    localStorage.removeItem(SESSION_STORAGE_KEYS.USER)
    localStorage.removeItem(SESSION_STORAGE_KEYS.EXPIRES_AT)
  },

  isSessionKey(key: string | null): boolean {
    return (
      key === null ||
      key === SESSION_STORAGE_KEYS.TOKEN ||
      key === SESSION_STORAGE_KEYS.USER ||
      key === SESSION_STORAGE_KEYS.EXPIRES_AT
    )
  },
}
