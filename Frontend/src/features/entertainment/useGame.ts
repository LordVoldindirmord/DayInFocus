import { useEffect, useRef, useState } from 'react'
import { uncertain, useRead } from '@shared/data'

type Action<T> =
  | { phase: 'pending' | 'checking'; result: T | null }
  | { phase: 'done'; result: T; notice?: string }
  | { phase: 'error'; error: unknown; result: T | null; needsCheck?: boolean }

// Для Таро родитель монтирует новый экземпляр при смене дня. У кубика один экземпляр на сессию.
export function useGame<T extends { id: string }>(
  key: string,
  read: (signal: AbortSignal) => Promise<T | null>,
  play: (signal: AbortSignal) => Promise<T>,
) {
  const last = useRead(key, read)
  const [current, setCurrent] = useState<Action<T> | null>(null)
  const request = useRef<AbortController | null>(null)
  useEffect(() => () => request.current?.abort(), [])

  const result = current ? current.result : last.data ?? null
  const pending = current?.phase === 'pending'
  const checking = current?.phase === 'checking'
  const needsCheck = current?.phase === 'error' && current.needsCheck

  async function run(checkOnly: boolean) {
    if (request.current || (!checkOnly && needsCheck)) return
    const controller = new AbortController()
    request.current = controller
    const { signal } = controller
    setCurrent({ phase: checkOnly ? 'checking' : 'pending', result })
    try {
      let failure: unknown
      if (!checkOnly) {
        try {
          const value = await play(signal)
          if (!signal.aborted) setCurrent({ phase: 'done', result: value })
          return
        } catch (error) {
          if (signal.aborted) return
          if (!uncertain(error)) {
            setCurrent({ phase: 'error', error, result })
            return
          }
          failure = error
          setCurrent({ phase: 'checking', result })
        }
      }
      // Потеря ответа не означает, что событие не создано. Повторяем только GET.
      const saved = await read(signal)
      if (signal.aborted) return
      if (saved && saved.id !== result?.id) {
        setCurrent({ phase: 'done', result: saved, notice: 'Ответ не подтвердился, но результат найден на сервере.' })
      } else {
        setCurrent({ phase: 'error', result: saved, error: failure ?? new Error() })
      }
    } catch (error) {
      if (!signal.aborted) setCurrent({ phase: 'error', result, error, needsCheck: true })
    } finally {
      request.current = null
    }
  }

  return {
    last, result, current, pending, checking, needsCheck,
    busy: pending || checking,
    initialLoading: last.loading && !current,
    readFailed: !current && last.error !== undefined,
    error: current?.phase === 'error' ? current.error : undefined,
    start: () => run(false),
    handleCheck: () => run(true),
  }
}

export function eventTime(value: string) {
  return new Date(value).toLocaleString('ru', { dateStyle: 'medium', timeStyle: 'short' })
}
