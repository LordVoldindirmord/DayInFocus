import { ApiError, httpClient, type HttpRequestOptions, type ResponseValidator } from '@shared/api'

export const str = (v: unknown): v is string => typeof v === 'string'
export const bool = (v: unknown): v is boolean => typeof v === 'boolean'
export const num = (v: unknown): v is number => typeof v === 'number' && Number.isFinite(v)
export const uuid = (v: unknown): v is string => str(v) &&
  /^[\da-f]{8}-(?:[\da-f]{4}-){3}[\da-f]{12}$/i.test(v) && /[1-9a-f]/i.test(v)
export const instant = (v: unknown): v is string => str(v) &&
  /^\d{4}-\d\d-\d\dT.+(Z|[+-]\d\d:\d\d)$/.test(v) && Number.isFinite(Date.parse(v))
export const day = (v: unknown): v is string => str(v) && /^\d{4}-\d\d-\d\d$/.test(v) &&
  !v.startsWith('0000') && Number.isFinite(Date.parse(v)) && new Date(v).toISOString().startsWith(v)
export const today = () => new Date().toISOString().slice(0, 10)
export const nullable = <T>(check: ResponseValidator<T>) =>
  (v: unknown): v is T | null => v === null || check(v)
export const array = <T>(check: ResponseValidator<T>) =>
  (v: unknown): v is T[] => Array.isArray(v) && v.every(check)
export const oneOf = <const T extends string[]>(...values: T) =>
  (v: unknown): v is T[number] => str(v) && values.includes(v)

export type Validated<F> = F extends ResponseValidator<infer T> ? T : never
export function shape<S extends Record<string, ResponseValidator<unknown>>>(fields: S) {
  return (v: unknown): v is { [K in keyof S]: Validated<S[K]> } =>
    typeof v === 'object' && v !== null && !Array.isArray(v) &&
    Object.entries(fields).every(([key, check]) => Object.hasOwn(v, key) && check(Reflect.get(v, key)))
}

export async function request<T>(path: string, options: HttpRequestOptions<T>, expected = 200): Promise<T> {
  const listener = unauthorized
  const { status, body } = await httpClient.request(path, options).catch((e: unknown) => {
    if (e instanceof ApiError && e.status === 401 && e.kind === 'http' &&
      !options.signal?.aborted && listener && listener === unauthorized) listener()
    throw e
  })
  if (status !== expected || !body) throw new ApiError('invalid-response', 'Неожиданный ответ')
  return body.data
}

export function uncertain(e: unknown) {
  return !(e instanceof ApiError) || e.kind !== 'http' || (e.status ?? 500) >= 500
}

export function errorText(e: unknown): string {
  if (!(e instanceof ApiError)) return 'Не удалось выполнить запрос. Проверьте подключение к API.'
  if (e.kind === 'aborted') return ''
  if (e.kind === 'network') return 'Нет связи с сервером. Проверьте подключение.'
  if (e.kind === 'invalid-response') return 'Сервер вернул данные в неожиданном формате.'
  if (e.status === 429) {
    const delay = e.retryAfter && (/^\d+$/.test(e.retryAfter) ? Number(e.retryAfter)
      : Math.ceil((Date.parse(e.retryAfter) - Date.now()) / 1000))
    return 'Слишком много запросов. Повторите ' + (delay && delay > 0 ? `через ${delay} с.` : 'позже.')
  }
  if (e.status === 401) return 'Войдите снова.'
  if (e.status === 403) return 'Для этого действия нет доступа.'
  if (e.status === 404) return 'Данные не найдены.'
  if (e.status === 409) return 'Данные изменились или уже существуют. Проверьте сохраненное значение.'
  if (e.status === 400 || e.status === 422) return 'Проверьте введенные данные.'
  return 'Ошибка сервера. Попробуйте позже.' + (e.requestId ? ' Код запроса ' + e.requestId : '')
}
export { useRead } from './useRead'

// Просроченный запрос от прежней сессии не может завершить новую.
let unauthorized: (() => void) | undefined
export function onUnauthorized(listener: () => void) {
  unauthorized = listener
  return () => { if (unauthorized === listener) unauthorized = undefined }
}
