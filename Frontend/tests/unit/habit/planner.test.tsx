// @vitest-environment jsdom
import { act, cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, expect, it, vi } from 'vitest'
import { Planner } from '@widgets/planner'
import { getDay, getHistory, setCompletion, type HabitDay } from '@entities/habit'

vi.mock('@entities/habit', () => ({ getDay: vi.fn(), getHistory: vi.fn(), setCompletion: vi.fn() }))
const date = '2024-01-31'
const id = '11111111-1111-4111-8111-111111111111'
const habit = { id, name: 'Чтение', createdAt: '2024-01-01T10:00:00Z' }
const list = (date: string, isCompleted: boolean) => ({ date, habits: [{ ...habit, isCompleted }] })
function panel(date: string, select = vi.fn()) {
  vi.mocked(getHistory).mockImplementation(async (from, to) => ({
    from, to, habits: [habit], completions: [{ habitId: id, date: from, isCompleted: true }],
  }))
  return <Planner date={date} onDate={select} />
}
afterEach(() => { cleanup(); vi.resetAllMocks() })

it('ограничивает день концом февраля, связывает историю по ID и дате', async () => {
  vi.mocked(getDay).mockResolvedValue(list(date, false))
  const select = vi.fn()
  render(panel(date, select))
  await screen.findByRole('button', { name: '2024-01-01, выполнено 1' })
  expect(getHistory).toHaveBeenCalledWith('2024-01-01', date, expect.any(AbortSignal))
  fireEvent.click(screen.getByLabelText('Следующий месяц'))
  expect(select).toHaveBeenCalledWith('2024-02-29')
})

it('игнорирует медленный ответ предыдущего дня', async () => {
  let finish!: (value: HabitDay) => void
  vi.mocked(getDay).mockReturnValueOnce(new Promise(resolve => { finish = resolve }))
    .mockResolvedValueOnce(list('2024-02-01', false))
  const view = render(panel(date))
  view.rerender(panel('2024-02-01'))
  const row = await screen.findByRole('checkbox')
  await act(async () => finish(list(date, true)))
  expect(row.getAttribute('aria-checked')).toBe('false')
  expect(getDay).toHaveBeenCalledTimes(2)
})

it('после обрыва сверяет отметку и не повторяет запись при двойном клике', async () => {
  vi.mocked(getDay).mockResolvedValueOnce(list(date, false)).mockResolvedValueOnce(list(date, true))
  vi.mocked(setCompletion).mockRejectedValueOnce(new Error())
  render(panel(date))
  const row = await screen.findByRole('checkbox')
  fireEvent.click(row)
  fireEvent.click(row)
  await waitFor(() => expect(row.getAttribute('aria-checked')).toBe('true'))
  expect(setCompletion).toHaveBeenCalledTimes(1)
  expect(getHistory).toHaveBeenCalledTimes(2)
})
