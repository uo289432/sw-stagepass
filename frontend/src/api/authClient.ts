import { httpClient } from './httpClient'
import type { LoginRequest, LoginResponse, RegisterRequest, UserDto } from '../types/models'

export const authClient = {
  async login(payload: LoginRequest): Promise<LoginResponse> {
    const { data } = await httpClient.post<LoginResponse>('/api/auth/login', payload)
    return data
  },

  async register(payload: RegisterRequest): Promise<UserDto> {
    const { data } = await httpClient.post<UserDto>('/api/auth/register', payload)
    return data
  },
}
