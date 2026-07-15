import { ApiError } from '../api/apiClient'

export function getErrorMessage(error: unknown): string {
  if (error instanceof ApiError || error instanceof Error) {
    return error.message
  }

  return 'Une erreur inattendue est survenue.'
}
