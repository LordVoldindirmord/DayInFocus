// @vitest-environment jsdom
import { act, cleanup, renderHook, waitFor } from '@testing-library/react'
import { afterEach, expect, it, vi } from 'vitest'
import { ApiError, httpClient } from '@shared/api'
import { bool, day, errorText, onUnauthorized, request, useRead } from '@shared/data'

afterEach(() => {
  cleanup()
  vi.restoreAllMocks()
})

function deferred<T>() {
  let resolve!: (value: T) => void
  const promise = new Promise<T>(done => { resolve = done })
  return { promise, resolve }
}

it('прерывает чтение дня A и игнорирует запоздалый результат после перехода на Б', async () => {
  const first = deferred<string>()
  const second = deferred<string>()
  const read = vi.fn((key: string, signal: AbortSignal) =>
    signal.aborted ? Promise.reject() : key === 'A' ? first.promise : second.promise)
  const { result, rerender } = renderHook((key: string) => useRead(key, signal => read(key, signal)),
    { initialProps: 'A' })
  rerender('Б')
  expect(read.mock.calls[0]?.[1].aborted).toBe(true)
  expect(result.current.loading).toBe(true)
  await act(async () => second.resolve('новый'))
  await act(async () => first.resolve('старый'))
  expect(result.current.data).toBe('новый')
  expect(result.current.error).toBeUndefined()
})

it('сохраняет данные при ошибке обновления и очищает при смене ключа', async () => {
  const read = vi.fn<() => Promise<number>>()
    .mockResolvedValueOnce(0).mockRejectedValueOnce(new Error()).mockReturnValue(deferred<number>().promise)
  const { result, rerender } = renderHook((key: string) => useRead(key, read), { initialProps: 'A' })
  await waitFor(() => expect(result.current.data).toBe(0))
  act(() => result.current.reload())
  await waitFor(() => expect(result.current.error).toBeInstanceOf(Error))
  expect(result.current.data).toBe(0)
  rerender('Б')
  expect(result.current.data).toBeUndefined()
  expect(result.current.error).toBeUndefined()
})

it('не завершает новую сессию из-за 401 от предыдущего аккаунта или из-за 403', async () => {
  const previous = vi.fn()
  const current = vi.fn()
  const leave = onUnauthorized(previous)
  const failure = (status: number) => new ApiError('http', '', { response: new Response(null, { status }) })
  vi.spyOn(httpClient, 'request').mockRejectedValueOnce(failure(401))
    .mockRejectedValueOnce(failure(403)).mockRejectedValueOnce(failure(401))
  const pending = request('/old', { validate: bool })
  leave()
  const unsubscribe = onUnauthorized(current)
  try {
    await expect(pending).rejects.toMatchObject({ status: 401 })
    await expect(request('/denied', { validate: bool })).rejects.toMatchObject({ status: 403 })
    expect(previous).not.toHaveBeenCalled()
    expect(current).not.toHaveBeenCalled()
    await expect(request('/expired', { validate: bool })).rejects.toMatchObject({ status: 401 })
    expect(current).toHaveBeenCalledTimes(1)
  } finally { unsubscribe() }
})

it('проверяет даты без переполнения и локального времени', () => {
  expect(['0001-01-01', '2024-02-29', '9999-12-31'].every(day)).toBe(true)
  expect(['0000-01-01', '2025-02-29', '2025-04-31', '2024-12-31T23:00Z'].some(day)).toBe(false)
})

it('поясняет интервал 429 и скрывает внутренний текст сервера', () => {
  const error = new ApiError('http', 'stack trace', {
    response: new Response(null, { status: 429, headers: { 'Retry-After': '37' } }),
  })
  expect(errorText(error)).toContain('37')
  expect(errorText(error)).not.toContain('stack')
})
