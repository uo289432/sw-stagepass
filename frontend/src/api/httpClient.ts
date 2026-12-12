import axios from 'axios'
import { env } from '../config/env'
import { authEvents } from '../lib/authEvents'
import { sessionStorageAdapter } from '../lib/sessionStorage'
import { ApiError, isApiError, normalizeHttpError } from './errors'

export { ApiError, isApiError, normalizeHttpError }

const AUTH_LOGIN_PATH = '/api/auth/login'

export const httpClient = axios.create({
  baseURL: env.apiBaseUrl,
  headers: { 'Content-Type': 'application/json' },
  timeout: env.apiTimeoutMs,
})

httpClient.interceptors.request.use((config) => {
  const token = sessionStorageAdapter.getToken()
  if (token) {
    config.headers.set('Authorization', `Bearer ${token}`)
  }
  return config
})

httpClient.interceptors.response.use(
  (response) => response,
  (error: unknown) => {
    const normalized = normalizeHttpError(error)
    const requestUrl = axios.isAxiosError(error) ? error.config?.url ?? '' : ''
    const isLoginAttempt = requestUrl.includes(AUTH_LOGIN_PATH)

    if (normalized.status === 401 && !isLoginAttempt && sessionStorageAdapter.getToken()) {
      authEvents.emitUnauthorized()
    }

    return Promise.reject(normalized)
  },
)
