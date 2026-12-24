export type ApiErrorKind = 'http' | 'network' | 'aborted' | 'invalid-response'

interface ApiErrorOptions {
  response?: Response
  description?: string | null
  cause?: unknown
}

/** Технический результат неудачного запроса. Сценарий определяет реакцию по kind и status. */
export class ApiError extends Error {
  readonly kind: ApiErrorKind
  readonly status: number | null
  readonly description: string | null
  readonly requestId: string | null
  readonly retryAfter: string | null

  constructor(kind: ApiErrorKind, message: string, options: ApiErrorOptions = {}) {
    super(message, { cause: options.cause })
    this.name = 'ApiError'
    this.kind = kind
    this.status = options.response?.status ?? null
    this.description = options.description ?? null
    this.requestId = options.response?.headers.get('X-Request-ID') ?? null
    this.retryAfter = options.response?.headers.get('Retry-After') ?? null
  }
}
