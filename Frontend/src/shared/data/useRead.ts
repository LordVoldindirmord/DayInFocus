import { useEffect, useEffectEvent, useState } from 'react'

type Result<T> = { key: string; data?: T; error?: unknown; revision: number }

// Смена ключа скрывает старый ответ еще до следующего эффекта.
export function useRead<T>(key: string, load: (signal: AbortSignal) => Promise<T>) {
  const [revision, setRevision] = useState(0)
  const [result, setResult] = useState<Result<T>>()
  if (result && result.key !== key) setResult(undefined)
  const read = useEffectEvent(load)
  useEffect(() => {
    const controller = new AbortController()
    const signal = controller.signal
    read(signal).then(data => {
      if (!signal.aborted) setResult({ key, revision, data })
    }, (error: unknown) => {
      if (!signal.aborted) setResult(previous => ({
        key, revision, error, data: previous?.key === key ? previous.data : undefined,
      }))
    })
    return () => controller.abort()
  }, [key, revision])
  const current = result?.key === key ? result : undefined
  const loading = current?.revision !== revision
  return {
    data: current?.data,
    error: loading ? undefined : current?.error,
    loading,
    reload: () => setRevision(n => n + 1),
  }
}
