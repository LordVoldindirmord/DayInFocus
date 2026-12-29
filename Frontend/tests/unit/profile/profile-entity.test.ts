import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import {
  calculateAge,
  getProfile,
  updateBirthDate,
  updateInterests,
  validateBirthDate,
  validateTopicIds,
  zodiacLabels,
} from '@entities/profile'

const apiOrigin = 'https://api.example.test'
const topicId = '11111111-1111-4111-8111-111111111111'

const profile = {
  birthDate: '2000-02-29',
  age: 26,
  zodiacSign: 'pisces',
  topics: [{ id: topicId, name: 'Наука', isSelected: true }],
}

function envelope(data: unknown, status = 200) {
  return Response.json({ description: null, data, isSuccess: true }, { status })
}

beforeEach(() => {
  vi.stubEnv('VITE_API_BASE_URL', apiOrigin)
})

afterEach(() => {
  vi.unstubAllEnvs()
  vi.unstubAllGlobals()
})

describe('Профиль: запросы и проверка данных', () => {
  it('читает профиль и отклоняет неожиданную форму ответа', async () => {
    const fetcher = vi.fn(async (request: Request) => {
      expect(request.method).toBe('GET')
      expect(request.url).toBe(`${apiOrigin}/api/account/profile`)
      expect(request.credentials).toBe('include')
      return envelope(profile)
    })
    vi.stubGlobal('fetch', fetcher)

    await expect(getProfile()).resolves.toEqual(profile)

    vi.stubGlobal('fetch', async () => envelope({ ...profile, zodiacSign: 'snake' }))
    await expect(getProfile()).rejects.toMatchObject({ kind: 'invalid-response', status: 200 })
  })

  it('отправляет дату рождения и выбранные темы методом PUT', async () => {
    const updated = { ...profile, birthDate: '1990-05-01', age: 36, zodiacSign: 'taurus' }
    vi.stubGlobal('fetch', vi.fn(async (request: Request) => {
      expect(request.method).toBe('PUT')
      expect(request.url).toBe(`${apiOrigin}/api/account/profile/birth-date`)
      expect(await request.json()).toEqual({ birthDate: '1990-05-01' })
      return envelope(updated)
    }))
    await expect(updateBirthDate('1990-05-01')).resolves.toEqual(updated)

    vi.stubGlobal('fetch', vi.fn(async (request: Request) => {
      expect(request.method).toBe('PUT')
      expect(request.url).toBe(`${apiOrigin}/api/account/profile/interests`)
      expect(await request.json()).toEqual({ topicIds: [topicId] })
      return envelope(profile)
    }))
    await expect(updateInterests([topicId])).resolves.toEqual(profile)
  })

  it('проверяет дату рождения и возраст с учетом 29 февраля', () => {
    expect(validateBirthDate('', '2026-03-01')).toBe('Укажите дату рождения.')
    expect(validateBirthDate('2023-02-29', '2026-03-01')).toBe('Укажите корректную дату рождения.')
    expect(validateBirthDate('2026-03-02', '2026-03-01')).toBe('Дата рождения не может быть в будущем.')
    expect(validateBirthDate('2020-03-01', '2026-02-28')).toBe('Возраст должен быть не меньше 6 лет.')
    expect(validateBirthDate('2000-02-29', '2006-02-28')).toBe('Возраст должен быть не меньше 6 лет.')
    expect(validateBirthDate('2000-02-29', '2006-03-01')).toBeNull()
    expect(calculateAge('2000-02-29', '2006-02-28')).toBe(5)
    expect(calculateAge('2000-02-29', '2006-03-01')).toBe(6)
  })

  it('проверяет выбор тем и подписи знаков зодиака', () => {
    const tooMany = Array.from(
      { length: 101 },
      (_, index) => `00000000-0000-4000-8000-${String(index + 1).padStart(12, '0')}`,
    )

    expect(validateTopicIds([])).toBe('Выберите хотя бы одну тему.')
    expect(validateTopicIds([topicId, topicId])).toBe('Темы не должны повторяться.')
    expect(validateTopicIds(['bad'])).toBe('Выберите корректные темы.')
    expect(validateTopicIds(tooMany)).toBe('Можно выбрать не больше 100 тем.')
    expect(validateTopicIds([topicId])).toBeNull()
    expect(zodiacLabels.pisces).toBe('Рыбы')
  })
})
