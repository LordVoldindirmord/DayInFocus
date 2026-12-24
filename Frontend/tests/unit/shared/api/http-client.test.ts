import { describe, expect, it, vi } from 'vitest'
import { createHttpClient, httpClient } from '@shared/api'

const apiOrigin = 'https://localhost:7166'
const validate = (value: unknown): value is string => typeof value === 'string'

describe('HTTP-клиент DayInFocus', () => {
  it('отправляет JSON с cookie и проверяет серверную оболочку', async () => {
    const envelope = { description: null, data: 'готово', isSuccess: true }
    const fetcher = vi.fn(async (request: Request) => {
      expect(request.url).toBe(`${apiOrigin}/test?limit=1`)
      expect(request.credentials).toBe('include')
      expect(request.headers.get('Content-Type')).toBe('application/json')
      expect(await request.json()).toEqual({ value: false })
      return Response.json(envelope, { status: 201 })
    })

    const client = createHttpClient(() => apiOrigin, fetcher)
    await expect(client.request('/test?limit=1', {
      method: 'POST', json: { value: false }, validate,
    })).resolves.toEqual({ status: 201, body: envelope })
  })

  it('отправляет FormData с boundary браузера и обрабатывает 204', async () => {
    const formData = new FormData()
    formData.set('name', 'example')
    const fetcher = vi.fn(async (request: Request) => {
      expect(request.headers.get('Content-Type')).toMatch(/^multipart\/form-data; boundary=/)
      expect((await request.formData()).get('name')).toBe('example')
      return new Response(null, { status: 204 })
    })

    const client = createHttpClient(() => apiOrigin, fetcher)
    const validateBody = vi.fn(validate)
    const validateResponse = (value: unknown): value is string => validateBody(value)
    await expect(client.request('/test', {
      method: 'POST', formData, headers: { 'Content-Type': 'multipart/form-data' }, validate: validateResponse,
    })).resolves.toEqual({ status: 204, body: null })
    expect(validateBody).not.toHaveBeenCalled()
  })

  it.each([401, 403, 404])('сохраняет статус %i без тела', async (status) => {
    const client = createHttpClient(() => apiOrigin, async () => new Response(null, { status }))
    await expect(client.request('/test', { validate })).rejects.toMatchObject({
      kind: 'http', status, description: null,
    })
  })

  it('сохраняет описание 429 и доступные заголовки DayInFocus', async () => {
    const client = createHttpClient(() => apiOrigin, async () => Response.json({
      description: 'Попробуйте позже', data: null, isSuccess: false,
    }, { status: 429, headers: { 'Retry-After': '60', 'X-Request-ID': 'example-id' } }))

    await expect(client.request('/test', { validate })).rejects.toMatchObject({
      kind: 'http', status: 429, description: 'Попробуйте позже', requestId: 'example-id', retryAfter: '60',
    })
  })

  it('читает описание из Problem Details', async () => {
    const client = createHttpClient(() => apiOrigin, async () => Response.json({
      title: 'Ошибка', detail: 'Подробности',
    }, { status: 500, headers: { 'Content-Type': 'application/problem+json' } }))

    await expect(client.request('/test', { validate })).rejects.toMatchObject({
      kind: 'http', status: 500, description: 'Подробности',
    })
  })

  it('сохраняет HTTP-статус для HTML от прокси', async () => {
    const client = createHttpClient(() => apiOrigin, async () => new Response('<h1>Bad gateway</h1>', {
      status: 502, headers: { 'Content-Type': 'text/html' },
    }))

    await expect(client.request('/test', { validate })).rejects.toMatchObject({
      kind: 'http', status: 502, message: 'Ошибка HTTP 502', description: null,
    })
  })

  it('отклоняет ответ 200 с неверными данными', async () => {
    const client = createHttpClient(() => apiOrigin, async () => Response.json({
      description: null, data: 123, isSuccess: true,
    }))

    await expect(client.request('/test', { validate })).rejects.toMatchObject({
      kind: 'invalid-response', status: 200,
    })
  })

  it('различает сбой сети и отмену во время запроса', async () => {
    const cause = new TypeError('Fetch failed')
    const controller = new AbortController()
    const fetcher = vi.fn<typeof fetch>()
      .mockRejectedValueOnce(cause)
      .mockImplementationOnce(async () => {
        controller.abort()
        throw cause
      })
    const client = createHttpClient(() => apiOrigin, fetcher)

    await expect(client.request('/test', { validate })).rejects.toMatchObject({ kind: 'network', cause })
    await expect(client.request('/test', { validate, signal: controller.signal })).rejects.toMatchObject({
      kind: 'aborted', cause: controller.signal.reason,
    })
    expect(fetcher).toHaveBeenCalledTimes(2)
  })

  it('отклоняет путь на другой origin до вызова fetch', async () => {
    const fetcher = vi.fn<typeof fetch>()
    const client = createHttpClient(() => apiOrigin, fetcher)

    await expect(client.request('//other.example/test', { validate })).rejects.toThrow(TypeError)
    expect(fetcher).not.toHaveBeenCalled()
  })

  it('общий клиент читает публичную HTTPS-настройку при запросе', async () => {
    vi.stubEnv('VITE_API_BASE_URL', 'http://localhost:5295')
    try {
      await expect(httpClient.request('/test', { validate })).rejects.toThrow('VITE_API_BASE_URL')
    } finally {
      vi.unstubAllEnvs()
    }
  })
})
