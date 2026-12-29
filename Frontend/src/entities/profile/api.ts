import { request } from '@shared/data'
import { isProfile } from './model'
import type { Profile } from './model'

export function getProfile(signal?: AbortSignal): Promise<Profile> {
  return request('/api/account/profile', { method: 'GET', signal, validate: isProfile })
}

export function updateBirthDate(birthDate: string): Promise<Profile> {
  return request('/api/account/profile/birth-date', {
    method: 'PUT',
    json: { birthDate },
    validate: isProfile,
  })
}

export function updateInterests(topicIds: string[]): Promise<Profile> {
  return request('/api/account/profile/interests', {
    method: 'PUT',
    json: { topicIds },
    validate: isProfile,
  })
}
