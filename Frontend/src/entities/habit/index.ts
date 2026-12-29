import { array, bool, day, instant, request, shape, str, uuid, type Validated } from '@shared/data'

const fields = { id: uuid, name: str, createdAt: instant }
const habit = shape(fields)
const completion = shape({ habitId: uuid, date: day, isCompleted: bool })
const list = shape({ date: day, habits: array(shape({ ...fields, isCompleted: bool })) })
const history = shape({ from: day, to: day, habits: array(habit), completions: array(completion) })
export type HabitDay = Validated<typeof list>
export type HabitHistory = Validated<typeof history>

export const getDay = (date: string, signal: AbortSignal) =>
  request('/api/habits?date=' + date, { signal, validate: (v): v is HabitDay => list(v) && v.date === date })

export const getHistory = (from: string, to: string, signal: AbortSignal) =>
  request('/api/habits/history?from=' + from + '&to=' + to, {
    signal, validate: (v): v is HabitHistory => history(v) && v.from === from && v.to === to,
  })

export const createHabit = (name: string) =>
  request('/api/habits', { method: 'POST', json: { name: name.trim() }, validate: habit }, 201)

export const setCompletion = (id: string, date: string, isCompleted: boolean) =>
  request('/api/habits/' + id + '/completion', {
    method: 'PUT', json: { date, isCompleted },
    validate: (v): v is Validated<typeof completion> => completion(v) && v.habitId === id && v.date === date,
  })
