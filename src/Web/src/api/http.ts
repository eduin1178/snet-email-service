// Mutator de Orval: todo request a la API pasa por aquí (ver skill `data-fetching`).

export type ProblemDetails = {
  type?: string
  title?: string
  status?: number
  detail?: string
  errors?: Record<string, string[]>
}

export class ApiError extends Error {
  readonly status: number
  readonly title: string
  readonly detail: string | undefined
  readonly errors: Record<string, string[]>

  constructor(status: number, problem: ProblemDetails) {
    super(problem.detail ?? problem.title ?? `Error ${status}`)
    this.name = 'ApiError'
    this.status = status
    this.title = problem.title ?? `Error ${status}`
    this.detail = problem.detail
    this.errors = problem.errors ?? {}
  }
}

export async function customFetch<T>(
  url: string,
  options?: RequestInit,
): Promise<T> {
  const response = await fetch(url, { ...options, credentials: 'include' })

  if (response.status === 401) {
    const returnUrl = encodeURIComponent(window.location.pathname)
    window.location.assign(`/login?returnUrl=${returnUrl}`)
  }

  if (!response.ok) {
    throw new ApiError(response.status, await readProblem(response))
  }

  if (response.status === 204 || response.status === 205) {
    return undefined as T
  }

  return (await response.json()) as T
}

async function readProblem(response: Response): Promise<ProblemDetails> {
  try {
    return (await response.json()) as ProblemDetails
  } catch {
    return { status: response.status, title: response.statusText }
  }
}

// Convierte los errores de validación (400) al formato de TanStack Form (skill `forms`).
export function toFieldErrors(error: ApiError): {
  form?: string
  fields: Record<string, string>
} {
  const fields: Record<string, string> = {}
  for (const [key, messages] of Object.entries(error.errors)) {
    const [first] = messages
    if (first) fields[toCamelCase(key)] = first
  }
  return { form: error.detail, fields }
}

function toCamelCase(key: string): string {
  return key.length === 0 ? key : key.charAt(0).toLowerCase() + key.slice(1)
}
