import { bool, day, instant, nullable, num, oneOf, shape, str, uuid, type Validated } from '@shared/data'

const zodiacSigns = [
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

const installationShape = shape({
  name: str,
  description: str,
  isEntertainment: bool,
})

const horoscopeShape = shape({
  zodiacSign: oneOf(...zodiacSigns),
  text: str,
  isEntertainment: bool,
})

const dailyShape = shape({
  date: day,
  installation: installationShape,
  horoscope: nullable(horoscopeShape),
})

export type Daily = Validated<typeof dailyShape>
export type Installation = Daily['installation']
export type Horoscope = NonNullable<Daily['horoscope']>

const tarotCardShape = shape({
  id: uuid,
  name: str,
  meaning: str,
  imageUrl: str,
})

export type TarotCard = Validated<typeof tarotCardShape>

const tarotDrawShape = shape({
  id: uuid,
  date: day,
  drawnAt: instant,
  card: tarotCardShape,
  isEntertainment: bool,
})

export type TarotDraw = Validated<typeof tarotDrawShape>

const lastTarotShape = shape({
  date: day,
  draw: nullable(tarotDrawShape),
})

export type LastTarot = Validated<typeof lastTarotShape>

const diceValue = (value: unknown): value is number =>
  num(value) && Number.isInteger(value) && value >= 1 && value <= 6

const diceRollShape = shape({
  id: uuid,
  value: diceValue,
  rolledAt: instant,
})

export type DiceRoll = Validated<typeof diceRollShape>

const lastDiceShape = shape({
  roll: nullable(diceRollShape),
})

export type LastDice = Validated<typeof lastDiceShape>

export const dailyCheck = dailyShape
export const lastTarotCheck = lastTarotShape
export const tarotDrawCheck = tarotDrawShape
export const lastDiceCheck = lastDiceShape
export const diceRollCheck = diceRollShape

const zodiacNames: Record<ZodiacSign, string> = {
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

export function zodiacName(sign: NonNullable<Daily['horoscope']>['zodiacSign']): string {
  return zodiacNames[sign]
}
