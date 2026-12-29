import { getApiBaseUrl } from '@shared/config'
import { ApiError } from './api-error'
import { isApiResponse, isRecord } from './api-response'
import type { HttpResponse, ResponseValidator } from './api-response'

type RequestPayload =
  | { json?: unknown; formData?: never }
  | { json?: never; formData: FormData }

export type HttpRequestOptions<T> = RequestPayload & {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE'
  headers?: HeadersInit
  credentials?: RequestCredentials
  signal?: AbortSignal
  validate: ResponseValidator<T>
}

function throwIfAborted(signal?: AbortSignal, response?: Response) {
  if (signal?.aborted) {
    throw new ApiError('aborted', 'Запрос отменен', { response, cause: signal.reason })
  }
}

function getDescription(body: unknown): string | null {
  if (!isRecord(body)) return null

  // Кроме общей оболочки возможен ответ ASP.NET Core в формате Problem Details.
  for (const field of [body.description, body.Description, body.detail, body.title]) {
    if (typeof field === 'string' && field.trim()) return field
  }

  return null
}

async function parseResponse<T>(
  response: Response,
  validate: ResponseValidator<T>,
  signal?: AbortSignal,
): Promise<HttpResponse<T>> {
  throwIfAborted(signal, response)
  if (response.status === 204) return { status: 204, body: null }

  const contentType = response.headers.get('Content-Type')?.split(';')[0]?.trim().toLowerCase()
  const isJson = contentType === 'application/json' || contentType?.endsWith('+json')
  let body: unknown

  if (isJson) {
    // Читаем тело отдельно от разбора JSON, чтобы различать обрыв соединения и неверный формат.
    let text: string
    try {
      text = await response.text()
    } catch (cause) {
      throwIfAborted(signal, response)
      if (!response.ok) {
        throw new ApiError('http', `Ошибка HTTP ${response.status}`, { response, cause })
      }

      throw new ApiError('network', 'Не удалось прочитать ответ сервера', { response, cause })
    }

    try {
      body = JSON.parse(text)
    } catch {
      // Для HTTP-ошибки достаточно статуса. Для успешного ответа нужна корректная оболочка.
    }
  }

  throwIfAborted(signal, response)

  const description = getDescription(body)
  if (!response.ok) {
    throw new ApiError('http', description ?? `Ошибка HTTP ${response.status}`, { response, description })
  }

  if (!isApiResponse(body) || !body.isSuccess || !validate(body.data)) {
    throw new ApiError('invalid-response', description ?? 'Неожиданный формат ответа API', { response, description })
  }

  return { status: response.status, body: { ...body, data: body.data } }
}

/** Создает транспорт. По умолчанию запросы передают cookie DayInFocus. */
export function createHttpClient(
  getBaseUrl: () => string = getApiBaseUrl,
  fetcher: (request: Request) => Promise<Response> = (request) => fetch(request),
) {
  return {
    async request<T>(path: string, options: HttpRequestOptions<T>): Promise<HttpResponse<T>> {
      const base = new URL(getBaseUrl())
      const url = new URL(path, base)

      if (!path.startsWith('/') || path.startsWith('//') || url.origin !== base.origin) {
        throw new TypeError('Укажите путь от корня API')
      }

      const { method = 'GET', signal, validate, credentials = 'include', json, formData } = options
      throwIfAborted(signal)

      const headers = new Headers(options.headers)
      headers.set('Accept', 'application/json, application/problem+json')
      let body: BodyInit | undefined

      if (formData !== undefined) {
        headers.delete('Content-Type')
        body = formData
      } else if (json !== undefined) {
        body = JSON.stringify(json)
        if (body === undefined) throw new TypeError('Значение нельзя передать в формате JSON')

        headers.set('Content-Type', 'application/json')
      }

      const request = new Request(url, { method, headers, body, credentials, signal, redirect: 'error' })
      let response: Response
      try {
        response = await fetcher(request)
      } catch (cause) {
        throwIfAborted(signal)
        throw new ApiError('network', 'Не удалось получить ответ сервера', { cause })
      }

      return parseResponse(response, validate, signal)
    },
  }
}

export const httpClient = createHttpClient()
