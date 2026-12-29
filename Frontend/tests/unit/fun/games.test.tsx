// @vitest-environment jsdom
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { Games } from '@widgets/games'

const origin = 'https://localhost:7166'

function ok(data: unknown, status = 200) {
  return Response.json({ description: null, data, isSuccess: true }, { status })
}

function drawFor(date: string, name: string, id: string, imageUrl = '/File/tarot/sun.svg') {
  return {
    id,
    date,
    drawnAt: '2026-03-08T10:00:00Z',
    card: {
      id: 'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa',
      name,
      meaning: `Толкование: ${name}.`,
      imageUrl,
    },
    isEntertainment: true,
  }
}

function rollFor(value: number, id: string) {
  return { id, value, rolledAt: '2026-03-08T10:00:00Z' }
}

function stubFetch(handler: (request: Request, url: URL) => Response | Promise<Response>) {
  const mock = vi.fn(async (request: Request) => {
    const url = new URL(request.url)
    return handler(request, url)
  })
  vi.stubGlobal('fetch', mock)
  return mock
}

describe('Плитки развлечений', () => {
  beforeEach(() => {
    vi.stubEnv('VITE_API_BASE_URL', origin)
  })

  afterEach(() => {
    cleanup()
    vi.unstubAllEnvs()
    vi.unstubAllGlobals()
  })

  it('показывает закрытую карту и пустой кубик без вытягивания и броска', async () => {
    const fetchMock = stubFetch((request, url) => {
      if (url.pathname === '/api/entertainment/tarot/last') {
        return ok({ date: url.searchParams.get('date'), draw: null })
      }
      if (url.pathname === '/api/entertainment/dice/last') return ok({ roll: null })
      throw new Error(`Неожиданный запрос: ${request.method} ${url.pathname}`)
    })

    const { container } = render(<Games date="2026-03-08" />)

    expect(screen.getByRole('heading', { level: 2, name: 'Таро дня' })).toBeTruthy()
    expect(screen.getByRole('heading', { level: 2, name: 'Кубик' })).toBeTruthy()
    await screen.findByText(/Карта еще не вытянута/)
    await screen.findByText('Кубик еще не бросали.')

    const panels = container.querySelectorAll('section.panel')
    expect(panels).toHaveLength(2)
    panels.forEach((panel) => expect(panel.querySelector('h2')).not.toBeNull())

    const back = screen.getByAltText('Закрытая карта Таро')
    expect(back.getAttribute('src')).toBe('/back.webp')
    expect(back.getAttribute('width')).toBe('300')
    expect(back.getAttribute('height')).toBe('480')
    expect(screen.getAllByText(/Развлекательный результат/)).toHaveLength(2)

    expect(fetchMock).toHaveBeenCalledTimes(2)
    expect(fetchMock.mock.calls.every(([request]) => request.method === 'GET')).toBe(true)
  })

  it('вытягивает карту только по нажатию и показывает данные ответа', async () => {
    const saved = drawFor('2026-03-08', 'Солнце', '22222222-2222-4222-8222-222222222222')
    let posts = 0

    const fetchMock = stubFetch(async (request, url) => {
      if (url.pathname === '/api/entertainment/tarot/last') {
        return ok({ date: url.searchParams.get('date'), draw: null })
      }
      if (url.pathname === '/api/entertainment/dice/last') return ok({ roll: null })
      if (url.pathname === '/api/entertainment/tarot/draw' && request.method === 'POST') {
        posts += 1
        expect(await request.json()).toEqual({ date: '2026-03-08' })
        return ok(saved, 201)
      }
      throw new Error(`Неожиданный запрос: ${request.method} ${url.pathname}`)
    })

    render(<Games date="2026-03-08" />)
    const button = await screen.findByRole('button', { name: 'Вытянуть карту' })
    expect(screen.getByAltText('Закрытая карта Таро')).toBeTruthy()

    fireEvent.click(button)

    expect(await screen.findByRole('heading', { level: 3, name: 'Солнце' })).toBeTruthy()
    expect(screen.getByText('Толкование: Солнце.')).toBeTruthy()
    const image = screen.getByAltText('Карта Таро: Солнце')
    expect(image.getAttribute('src')).toBe(`${origin}/File/tarot/sun.svg`)
    expect(image.getAttribute('width')).toBe('300')
    expect(image.getAttribute('height')).toBe('480')
    expect(screen.queryByAltText('Закрытая карта Таро')).toBeNull()
    expect(screen.getByRole('button', { name: 'Вытянуть еще раз' })).toBeTruthy()
    expect(posts).toBe(1)
    expect(fetchMock.mock.calls.filter(([request]) => request.method === 'POST')).toHaveLength(1)
  })

  it('при смене дня перечитывает карту, сохраняет кубик и не запускает POST', async () => {
    const first = drawFor('2026-03-08', 'Солнце', '22222222-2222-4222-8222-222222222222')
    const second = drawFor(
      '2026-03-09',
      'Луна',
      '44444444-4444-4444-8444-444444444444',
      '/File/tarot/moon.svg',
    )
    const savedRoll = rollFor(3, '33333333-3333-4333-8333-333333333333')

    const fetchMock = stubFetch((request, url) => {
      if (url.pathname === '/api/entertainment/tarot/last') {
        const date = url.searchParams.get('date')
        return ok({ date, draw: date === '2026-03-08' ? first : second })
      }
      if (url.pathname === '/api/entertainment/dice/last') return ok({ roll: savedRoll })
      throw new Error(`Неожиданный запрос: ${request.method} ${url.pathname}`)
    })

    const { rerender } = render(<Games date="2026-03-08" />)
    expect(await screen.findByRole('heading', { level: 3, name: 'Солнце' })).toBeTruthy()
    expect(await screen.findByText('Выпало: 3')).toBeTruthy()

    rerender(<Games date="2026-03-09" />)

    expect(await screen.findByRole('heading', { level: 3, name: 'Луна' })).toBeTruthy()
    expect(screen.queryByRole('heading', { level: 3, name: 'Солнце' })).toBeNull()
    expect(screen.getByText('Выпало: 3')).toBeTruthy()

    const diceGets = fetchMock.mock.calls.filter(
      ([request]) => new URL(request.url).pathname === '/api/entertainment/dice/last',
    )
    expect(diceGets).toHaveLength(1)
    expect(fetchMock.mock.calls.some(([request]) => request.method === 'POST')).toBe(false)
  })

  it('после неоднозначной ошибки POST перечитывает сохраненное вытягивание', async () => {
    const saved = drawFor('2026-03-08', 'Звезда', '55555555-5555-4555-8555-555555555555')
    let tarotGets = 0
    let posts = 0

    const fetchMock = stubFetch((request, url) => {
      if (url.pathname === '/api/entertainment/tarot/last') {
        tarotGets += 1
        return ok({ date: url.searchParams.get('date'), draw: tarotGets === 1 ? null : saved })
      }
      if (url.pathname === '/api/entertainment/dice/last') return ok({ roll: null })
      if (url.pathname === '/api/entertainment/tarot/draw') {
        posts += 1
        return Promise.reject(new TypeError('Failed to fetch'))
      }
      throw new Error(`Неожиданный запрос: ${request.method} ${url.pathname}`)
    })

    render(<Games date="2026-03-08" />)
    fireEvent.click(await screen.findByRole('button', { name: 'Вытянуть карту' }))

    expect(await screen.findByRole('heading', { level: 3, name: 'Звезда' })).toBeTruthy()
    expect(screen.getByText(/Ответ не подтвердился/)).toBeTruthy()
    expect(posts).toBe(1)
    expect(tarotGets).toBe(2)
    expect(fetchMock.mock.calls.filter(([request]) => request.method === 'POST')).toHaveLength(1)
  })

  it('не показывает ответ вытягивания, начатого для предыдущего дня', async () => {
    const oldDraw = drawFor('2026-03-08', 'Солнце', '88888888-8888-4888-8888-888888888888')
    let releasePost: (response: Response) => void = () => undefined
    const postResponse = new Promise<Response>((resolve) => {
      releasePost = resolve
    })
    let postStarted = false

    stubFetch((request, url) => {
      if (url.pathname === '/api/entertainment/tarot/last') {
        return ok({ date: url.searchParams.get('date'), draw: null })
      }
      if (url.pathname === '/api/entertainment/dice/last') return ok({ roll: null })
      if (url.pathname === '/api/entertainment/tarot/draw') {
        postStarted = true
        return postResponse
      }
      throw new Error(`Неожиданный запрос: ${request.method} ${url.pathname}`)
    })

    const { rerender } = render(<Games date="2026-03-08" />)
    fireEvent.click(await screen.findByRole('button', { name: 'Вытянуть карту' }))
    await waitFor(() => expect(postStarted).toBe(true))

    rerender(<Games date="2026-03-09" />)
    await screen.findByRole('button', { name: 'Вытянуть карту' })
    releasePost(ok(oldDraw, 201))

    await waitFor(() => expect(screen.queryByText('Толкование: Солнце.')).toBeNull())
    expect(screen.getByAltText('Закрытая карта Таро')).toBeTruthy()
    expect(screen.queryByRole('heading', { level: 3, name: 'Солнце' })).toBeNull()
  })

  it('показывает ошибку чтения и повторяет только безопасный запрос', async () => {
    const saved = drawFor('2026-03-08', 'Звезда', '66666666-6666-4666-8666-666666666666')
    let tarotGets = 0

    const fetchMock = stubFetch((request, url) => {
      if (url.pathname === '/api/entertainment/tarot/last') {
        tarotGets += 1
        if (tarotGets === 1) {
          return Response.json({ description: 'Сбой', data: null, isSuccess: false }, { status: 500 })
        }
        return ok({ date: url.searchParams.get('date'), draw: saved })
      }
      if (url.pathname === '/api/entertainment/dice/last') return ok({ roll: null })
      throw new Error(`Неожиданный запрос: ${request.method} ${url.pathname}`)
    })

    render(<Games date="2026-03-08" />)
    const retry = await screen.findByRole('button', { name: 'Повторить' })
    expect(screen.getByRole('alert').textContent).toContain('Ошибка сервера')

    fireEvent.click(retry)

    expect(await screen.findByRole('heading', { level: 3, name: 'Звезда' })).toBeTruthy()
    expect(tarotGets).toBe(2)
    expect(fetchMock.mock.calls.some(([request]) => request.method === 'POST')).toBe(false)
  })

  it('бросает кубик по нажатию и показывает выпавшее значение', async () => {
    const result = rollFor(5, '77777777-7777-4777-8777-777777777777')
    let posts = 0

    const fetchMock = stubFetch(async (request, url) => {
      if (url.pathname === '/api/entertainment/tarot/last') {
        return ok({ date: url.searchParams.get('date'), draw: null })
      }
      if (url.pathname === '/api/entertainment/dice/last') return ok({ roll: null })
      if (url.pathname === '/api/entertainment/dice/roll' && request.method === 'POST') {
        posts += 1
        expect(request.headers.get('Content-Type')).toBeNull()
        expect(request.body).toBeNull()
        return ok(result, 201)
      }
      throw new Error(`Неожиданный запрос: ${request.method} ${url.pathname}`)
    })

    render(<Games date="2026-03-08" />)
    fireEvent.click(await screen.findByRole('button', { name: 'Бросить кубик' }))

    expect(await screen.findByText('Выпало: 5')).toBeTruthy()
    const die = screen.getByRole('img', { name: 'Кубик, выпало 5' })
    expect(die.querySelectorAll('[data-face]')).toHaveLength(6)
    expect(die.querySelectorAll('[data-face="5"] span')).toHaveLength(5)
    expect(screen.getByRole('button', { name: 'Бросить еще раз' })).toBeTruthy()
    expect(posts).toBe(1)
    expect(fetchMock.mock.calls.filter(([request]) => request.method === 'POST')).toHaveLength(1)
  })
})
