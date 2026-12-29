// @vitest-environment jsdom
import { act, cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { NewsFeed } from '@widgets/news'
import { articleLink, type Feed } from '@entities/news'

const id = '11111111-1111-4111-8111-111111111111'
const topic = { topicId: id, name: 'Наука', isSelected: true, feedbackWeight: 0 }
const item = {
  id, sourceId: id, topicId: id, sourceName: 'Комитет', topicName: 'Наука',
  title: 'Публикация', url: 'https://example.test/news', publishedAt: null, isInteresting: null,
  canRate: true, dataMode: 'live',
  reason: { summary: 'По интересам', isSelectedTopic: true, interestBonus: 0.6, feedbackWeight: 0, score: 0.6 },
} as const
const feed: Feed = {
  items: [item], personalization: { topics: [topic] },
  sources: [{ id, name: 'Комитет', topicId: id, state: 'unavailable', message: 'Сбой RSS', lastSuccessfulFetchAt: null }],
}
const reply = (data: unknown) => Response.json({ description: null, isSuccess: true, data })
const fetcher = vi.fn<(request: Request) => Promise<Response>>()
const panel = (revision = 0) => <NewsFeed revision={revision} onProfile={vi.fn()} />
const click = (name: string) => fireEvent.click(screen.getByRole('button', { name }))

beforeEach(() => {
  vi.stubGlobal('fetch', fetcher)
  vi.stubEnv('VITE_API_BASE_URL', 'https://localhost:7166')
})
afterEach(() => {
  cleanup()
  vi.resetAllMocks()
  vi.unstubAllGlobals()
  vi.unstubAllEnvs()
})

it('различает кеш и снимок при сбое источника, не активирует опасную ссылку', async () => {
  fetcher.mockResolvedValueOnce(reply({ ...feed, items: [
    { ...item, dataMode: 'cached' },
    { ...item, id: crypto.randomUUID(), dataMode: 'sample', canRate: false, title: 'Снимок', url: 'javascript:alert(1)' },
  ] }))
  render(panel())
  await screen.findByText(/Из кеша/)
  expect(screen.getByText(/Демонстрационный снимок/)).toBeTruthy()
  expect(screen.getByText(/проблемы с источниками/)).toBeTruthy()
  expect(screen.getAllByRole('link')).toHaveLength(1)
  expect(screen.getAllByRole('button', { name: 'Интересно' })).toHaveLength(1)
  expect(screen.getByText('Оценки недоступны')).toBeTruthy()
  expect(articleLink('data:text/html,test')).toBeUndefined()
})

it('отличает сбой API от пустой ленты', async () => {
  fetcher.mockRejectedValueOnce(new Error()).mockResolvedValueOnce(reply({ ...feed, items: [] }))
  render(panel())
  await screen.findByText(/Нет связи/)
  click('Повторить')
  await screen.findByText(/Публикаций пока нет/)
  expect(fetcher.mock.calls.every(([req]) => req.method === 'GET')).toBe(true)
})

it('показывает поправку без выдуманного изменения позиции, сохраняет отрицательную оценку', async () => {
  const next = { ...topic, feedbackWeight: -0.1 }
  fetcher.mockResolvedValueOnce(reply(feed))
    .mockResolvedValueOnce(reply({ articleId: id, isInteresting: false, topic: next }))
    .mockResolvedValueOnce(reply({ ...feed, personalization: { topics: [next] },
      items: [{ ...item, isInteresting: false, reason: { ...item.reason, feedbackWeight: -0.1, score: 0.5 } }] }))
  render(panel())
  await screen.findByText('Публикация')
  click('Неинтересно')
  click('Неинтересно')
  await screen.findByText(/Место не изменилось/)
  expect(screen.getByRole('button', { name: 'Неинтересно' }).getAttribute('aria-pressed')).toBe('true')
  click('Почему эта новость?')
  expect(screen.getByText(/Итоговый балл 0,50/)).toBeTruthy()
  expect(fetcher.mock.calls.map(([r]) => r.method)).toEqual(['GET', 'PUT', 'GET'])
  expect(await fetcher.mock.calls[1]![0].json()).toEqual({ isInteresting: false })
})

it('не возвращает старую ленту после смены интересов', async () => {
  let finish!: (value: Response) => void
  fetcher.mockReturnValueOnce(new Promise(resolve => { finish = resolve }))
    .mockResolvedValueOnce(reply({ ...feed, items: [] }))
  const view = render(panel())
  view.rerender(panel(1))
  await screen.findByText(/Публикаций пока нет/)
  await act(async () => finish(reply(feed)))
  expect(screen.queryByText('Публикация')).toBeNull()
})

it('после неоднозначного сбоя повторяет только чтение', async () => {
  fetcher.mockResolvedValueOnce(reply(feed)).mockRejectedValueOnce(new Error())
    .mockRejectedValueOnce(new Error()).mockResolvedValueOnce(reply(feed))
  render(panel())
  await screen.findByText('Публикация')
  click('Интересно')
  await screen.findByText(/Нет связи/)
  click('Неинтересно')
  click('Повторить')
  await waitFor(() => expect(fetcher).toHaveBeenCalledTimes(4))
  expect(fetcher.mock.calls.map(([r]) => r.method)).toEqual(['GET', 'PUT', 'GET', 'GET'])
})
