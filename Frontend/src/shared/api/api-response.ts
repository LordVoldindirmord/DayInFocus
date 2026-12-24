/** Общая JSON-оболочка DayInFocus. Тип data задает вызывающая операция. */
export interface ApiResponse<T> {
  description: string | null
  data: T
  isSuccess: boolean
}

export interface HttpResponse<T> {
  status: number
  /** При HTTP 204 сервер не присылает тело. */
  body: ApiResponse<T> | null
}

export type ResponseValidator<T> = (value: unknown) => value is T

export function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}

export function isApiResponse(value: unknown): value is ApiResponse<unknown> {
  return isRecord(value) &&
    (typeof value.description === 'string' || value.description === null) &&
    Object.hasOwn(value, 'data') &&
    typeof value.isSuccess === 'boolean'
}
