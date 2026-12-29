import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  drawTarot,
  getDaily,
  getLastDice,
  getLastTarot,
  rollDice,
  zodiacName,
  type Daily,
} from '@entities/entertainment'

const origin = 'https://localhost:7166'

const card = {
  id: '11111111-1111-4111-8111-111111111111',
  name: 'Солнце',
  meaning: 'Ясный день и хорошее настроение.',
  imageUrl: '/File/tarot/sun.svg',
}

const draw = {
  id: '22222222-2222-4222-8222-222222222222',
  date: '2026-03-08',
  drawnAt: '2026-03-08T09:30:00Z',
  card,
  isEntertainment: true,
}

const roll = {
  id: '33333333-3333-4333-8333-333333333333',
  value: 5,
  rolledAt: '2026-03-08T09:31:00Z',
}

const daily: Daily = {
  date: '2026-03-08',
  installation: {
    name: 'Спокойное утро',
    description: 'Начните день с небольшой паузы.',
    isEntertainment: true,
  },
  horoscope: {
    zodiacSign: 'pisces',
    text: 'Сегодня хорошо подходят творческие задачи.',
    isEntertainment: true,
  },
}

function ok(data: unknown, status = 200) {
  return Response.json({ description: null, data, isSuccess: true }, { status })
}

describe('API развлечений', () => {
  beforeEach(() => {
    vi.stubEnv('VITE_API_BASE_URL', origin)
  })

  afterEach(() => {
    vi.unstubAllEnvs()
    vi.unstubAllGlobals()
  })

  it('читает ежедневные материалы и переводит знак зодиака', async () => {
    const fetchMock = vi.fn(async (request: Request) => {
      expect(request.method).toBe('GET')
      expect(request.url).toBe(`${origin}/api/entertainment/daily?date=2026-03-08`)
      return ok(daily)
    })
    vi.stubGlobal('fetch', fetchMock)

    await expect(getDaily('2026-03-08')).resolves.toEqual(daily)
    expect(fetchMock).toHaveBeenCalledTimes(1)
    expect(zodiacName('pisces')).toBe('Рыбы')
    expect(zodiacName('capricorn')).toBe('Козерог')
  })

  it('допускает пустой гороскоп и отклоняет неверный знак зодиака', async () => {
    const fetchMock = vi.fn<typeof fetch>()
      .mockResolvedValueOnce(ok({ ...daily, horoscope: null }))
      .mockResolvedValueOnce(ok({ ...daily, horoscope: { ...daily.horoscope, zodiacSign: 'snake' } }))
    vi.stubGlobal('fetch', fetchMock)

    await expect(getDaily('2026-03-08')).resolves.toMatchObject({ horoscope: null })
    await expect(getDaily('2026-03-08')).rejects.toMatchObject({ kind: 'invalid-response' })
  })

  it('читает последнее вытягивание, включая null', async () => {
    const fetchMock = vi.fn(async (request: Request) => {
      expect(request.url).toBe(`${origin}/api/entertainment/tarot/last?date=2026-03-08`)
      return ok({ date: '2026-03-08', draw: null })
    })
    vi.stubGlobal('fetch', fetchMock)

    await expect(getLastTarot('2026-03-08')).resolves.toEqual({ date: '2026-03-08', draw: null })
  })

  it('отправляет дату при вытягивании карты и ждет ответ 201', async () => {
    const fetchMock = vi.fn(async (request: Request) => {
      expect(request.url).toBe(`${origin}/api/entertainment/tarot/draw`)
      expect(request.method).toBe('POST')
      expect(request.headers.get('Content-Type')).toBe('application/json')
      expect(await request.json()).toEqual({ date: '2026-03-08' })
      return ok(draw, 201)
    })
    vi.stubGlobal('fetch', fetchMock)

    await expect(drawTarot('2026-03-08')).resolves.toEqual(draw)
    expect(fetchMock).toHaveBeenCalledTimes(1)
  })

  it('отклоняет карту с ошибкой формата и статус 200 вместо 201', async () => {
    const fetchMock = vi.fn<typeof fetch>()
      .mockResolvedValueOnce(ok({ ...draw, card: { ...card, id: 'not-guid' } }, 201))
      .mockResolvedValueOnce(ok(draw, 200))
    vi.stubGlobal('fetch', fetchMock)

    await expect(drawTarot('2026-03-08')).rejects.toMatchObject({ kind: 'invalid-response' })
    await expect(drawTarot('2026-03-08')).rejects.toMatchObject({ kind: 'invalid-response' })
  })

  it('читает последний бросок кубика, включая null', async () => {
    const fetchMock = vi.fn(async (request: Request) => {
      expect(request.url).toBe(`${origin}/api/entertainment/dice/last`)
      expect(request.method).toBe('GET')
      return ok({ roll: null })
    })
    vi.stubGlobal('fetch', fetchMock)

    await expect(getLastDice()).resolves.toEqual({ roll: null })
  })

  it('бросает кубик без тела запроса и проверяет значение от 1 до 6', async () => {
    const fetchMock = vi.fn(async (request: Request) => {
      expect(request.url).toBe(`${origin}/api/entertainment/dice/roll`)
      expect(request.method).toBe('POST')
      expect(request.headers.get('Content-Type')).toBeNull()
      expect(request.body).toBeNull()
      return ok(roll, 201)
    })
    vi.stubGlobal('fetch', fetchMock)

    await expect(rollDice()).resolves.toEqual(roll)
    expect(fetchMock).toHaveBeenCalledTimes(1)

    vi.stubGlobal('fetch', vi.fn(async () => ok({ ...roll, value: 7 }, 201)))
    await expect(rollDice()).rejects.toMatchObject({ kind: 'invalid-response' })
  })
})
