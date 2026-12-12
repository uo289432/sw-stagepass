import { createContext } from 'react'
import type { LoginRequest, RegisterRequest, UserDto, UserRole } from '../types/models'

export interface AuthContextValue {
  user: UserDto | null
  token: string | null
  isAuthenticated: boolean
  isAdmin: boolean
  isPromoter: boolean
  /** True for Promoter or Admin roles (grants Studio Panel access). */
  canManageStudio: boolean
  hasRole: (...roles: UserRole[]) => boolean
  login: (payload: LoginRequest) => Promise<UserDto>
  register: (payload: RegisterRequest) => Promise<UserDto>
  logout: () => void
}

export const AuthContext = createContext<AuthContextValue | undefined>(undefined)
