import { request } from '@shared/data'
import {
  dailyCheck,
  diceRollCheck,
  lastDiceCheck,
  lastTarotCheck,
  tarotDrawCheck,
  type Daily,
  type DiceRoll,
  type LastDice,
  type LastTarot,
  type TarotDraw,
} from './model'

const api = '/api/entertainment'

export function getDaily(date: string, signal?: AbortSignal): Promise<Daily> {
  return request(`${api}/daily?date=${encodeURIComponent(date)}`, {
    signal,
    validate: dailyCheck,
  })
}

export function getLastTarot(date: string, signal?: AbortSignal): Promise<LastTarot> {
  return request(`${api}/tarot/last?date=${encodeURIComponent(date)}`, {
    signal,
    validate: lastTarotCheck,
  })
}

export function drawTarot(date: string, signal?: AbortSignal): Promise<TarotDraw> {
  return request(`${api}/tarot/draw`, {
    method: 'POST',
    json: { date },
    signal,
    validate: tarotDrawCheck,
  }, 201)
}

export function getLastDice(signal?: AbortSignal): Promise<LastDice> {
  return request(`${api}/dice/last`, {
    signal,
    validate: lastDiceCheck,
  })
}

export function rollDice(signal?: AbortSignal): Promise<DiceRoll> {
  return request(`${api}/dice/roll`, {
    method: 'POST',
    signal,
    validate: diceRollCheck,
  }, 201)
}
