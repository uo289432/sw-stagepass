import axios, { AxiosError } from 'axios'
import type { ApiProblemDetails } from '../types/models'

export interface ApiErrorOptions {
  status: number
  title: string
  message: string
  code?: string
  details?: ApiProblemDetails
}

/** Normalized domain error exposed by the API communication layer. */
export class ApiError extends Error {
  readonly status: number
  readonly title: string
  readonly code?: string
  readonly details?: ApiProblemDetails

  constructor({ status, title, message, code, details }: ApiErrorOptions) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.title = title
    this.code = code
    this.details = details
  }
}

export function isApiError(error: unknown): error is ApiError {
  return error instanceof ApiError
}

export function getErrorMessage(error: unknown, fallback = 'An unexpected error occurred.'): string {
  if (isApiError(error)) return error.message
  if (error instanceof Error && error.message) return error.message
  return fallback
}

function flattenValidationErrors(errors?: Record<string, string[]>): string | undefined {
  if (!errors) return undefined
  const messages = Object.values(errors).flat().filter(Boolean)
  return messages.length > 0 ? messages.join(' ') : undefined
}

function extractProblemDetails(data: unknown): ApiProblemDetails | undefined {
  if (typeof data === 'object' && data !== null) {
    return data as ApiProblemDetails
  }
  return undefined
}

export function normalizeHttpError(error: unknown): ApiError {
  if (isApiError(error)) return error

  if (axios.isAxiosError(error)) {
    const axiosError = error as AxiosError<ApiProblemDetails | string>
    const response = axiosError.response

    if (!response) {
      return new ApiError({
        status: 0,
        title: 'Connection error',
        message: 'Unable to reach the server. Please check your network connection and try again.',
      })
    }

    const { status } = response
    const problem = extractProblemDetails(response.data)
    const backendDetail = problem?.detail ?? flattenValidationErrors(problem?.errors)

    switch (status) {
      case 400:
        return new ApiError({
          status,
          title: 'Invalid request',
          message: backendDetail ?? 'The request contains invalid data. Please review the submitted fields.',
          details: problem,
        })
      case 401:
        return new ApiError({
          status,
          title: 'Unauthorized',
          message: backendDetail ?? 'Invalid credentials or expired session. Please sign in again.',
          details: problem,
        })
      case 403:
        return new ApiError({
          status,
          title: 'Access denied',
          message: backendDetail ?? 'You do not have sufficient permissions to perform this action.',
          details: problem,
        })
      case 404:
        return new ApiError({
          status,
          title: 'Not found',
          message: backendDetail ?? 'The requested resource does not exist or is no longer available.',
          details: problem,
        })
      case 409:
        return new ApiError({
          status,
          title: 'Operation conflict',
          message:
            backendDetail ??
            'The operation conflicts with the current state (for example, sold-out tickets or duplicate entry).',
          details: problem,
        })
      case 429:
        return new ApiError({
          status,
          title: 'Too many requests',
          message: 'Rate limit exceeded. Please wait a few seconds before trying again.',
          details: problem,
        })
      default:
        if (status >= 500) {
          return new ApiError({
            status,
            title: 'Server error',
            message: 'An internal server error occurred. Please try again later.',
            details: problem,
          })
        }
        return new ApiError({
          status,
          title: problem?.title ?? 'Error',
          message: backendDetail ?? 'An unexpected error occurred while processing the request.',
          details: problem,
        })
    }
  }

  if (error instanceof Error) {
    return new ApiError({ status: -1, title: 'Error', message: error.message })
  }

  return new ApiError({ status: -1, title: 'Error', message: 'An unexpected error occurred.' })
}
