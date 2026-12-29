import { array, bool, day, nullable, num, oneOf, shape, str, today, uuid } from '@shared/data'
import type { Validated } from '@shared/data'

export const zodiacSigns = [
  'aries',
  'taurus',
  'gemini',
  'cancer',
  'leo',
  'virgo',
  'libra',
  'scorpio',
  'sagittarius',
  'capricorn',
  'aquarius',
  'pisces',
] as const

export type ZodiacSign = (typeof zodiacSigns)[number]

export const zodiacLabels: Record<ZodiacSign, string> = {
  aries: 'Овен',
  taurus: 'Телец',
  gemini: 'Близнецы',
  cancer: 'Рак',
  leo: 'Лев',
  virgo: 'Дева',
  libra: 'Весы',
  scorpio: 'Скорпион',
  sagittarius: 'Стрелец',
  capricorn: 'Козерог',
  aquarius: 'Водолей',
  pisces: 'Рыбы',
}

const isAge = (value: unknown): value is number =>
  num(value) && Number.isInteger(value) && value >= 0

const isZodiacSign = oneOf(...zodiacSigns)

const isTopic = shape({
  id: uuid,
  name: str,
  isSelected: bool,
})

export const isProfile = shape({
  birthDate: nullable(day),
  age: nullable(isAge),
  zodiacSign: nullable(isZodiacSign),
  topics: array(isTopic),
})

export type InterestTopic = Validated<typeof isTopic>
export type Profile = Validated<typeof isProfile>

function toUtcDate(value: string): Date | null {
  if (!day(value)) return null
  const date = new Date(`${value}T00:00:00Z`)
  return Number.isNaN(date.getTime()) ? null : date
}

export function calculateAge(birthDate: string, currentDate = today()): number | null {
  const birth = toUtcDate(birthDate)
  const current = toUtcDate(currentDate)
  if (!birth || !current) return null

  let age = current.getUTCFullYear() - birth.getUTCFullYear()
  const monthDiff = current.getUTCMonth() - birth.getUTCMonth()
  if (monthDiff < 0 || (monthDiff === 0 && current.getUTCDate() < birth.getUTCDate())) {
    age -= 1
  }
  return age
}

export function validateBirthDate(value: string, currentDate = today()): string | null {
  const date = value.trim()
  if (!date) return 'Укажите дату рождения.'

  const birth = toUtcDate(date)
  const current = toUtcDate(currentDate)
  if (!birth || !current) return 'Укажите корректную дату рождения.'
  if (birth.getTime() > current.getTime()) return 'Дата рождения не может быть в будущем.'

  const age = calculateAge(date, currentDate)
  if (age === null || age < 6) return 'Возраст должен быть не меньше 6 лет.'
  return null
}

export function validateTopicIds(topicIds: string[]): string | null {
  if (topicIds.length === 0) return 'Выберите хотя бы одну тему.'
  if (topicIds.length > 100) return 'Можно выбрать не больше 100 тем.'
  if (new Set(topicIds).size !== topicIds.length) return 'Темы не должны повторяться.'
  if (!topicIds.every(uuid)) return 'Выберите корректные темы.'
  return null
}
