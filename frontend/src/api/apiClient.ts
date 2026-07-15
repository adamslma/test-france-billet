const DEFAULT_API_BASE_URL = 'http://localhost:5258/api'

const API_BASE_URL = (
  import.meta.env.VITE_API_BASE_URL ?? DEFAULT_API_BASE_URL
).replace(/\/+$/, '')

export interface ApiProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  instance?: string
  traceId?: string
}

export class ApiError extends Error {
  readonly status: number
  readonly problem?: ApiProblemDetails

  constructor(status: number, message: string, problem?: ApiProblemDetails) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.problem = problem
  }
}

async function readProblemDetails(
  response: Response,
): Promise<ApiProblemDetails | undefined> {
  const contentType = response.headers.get('content-type')

  if (!contentType?.includes('json')) {
    return undefined
  }

  return (await response.json()) as ApiProblemDetails
}

export async function apiClient<T>(
  path: string,
  init: RequestInit = {},
): Promise<T> {
  const headers = new Headers(init.headers)

  if (init.body !== undefined && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json')
  }

  headers.set('Accept', 'application/json')

  const response = await fetch(`${API_BASE_URL}${path}`, {
    ...init,
    headers,
  })

  if (!response.ok) {
    const problem = await readProblemDetails(response)
    const message =
      problem?.detail ?? problem?.title ?? `API request failed (${response.status}).`

    throw new ApiError(response.status, message, problem)
  }

  if (response.status === 204) {
    return undefined as T
  }

  return (await response.json()) as T
}
