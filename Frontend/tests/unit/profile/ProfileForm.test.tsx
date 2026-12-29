/** @vitest-environment jsdom */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { ApiError } from '@shared/api'
import { ProfileForm } from '@features/profile'
import { getProfile, updateBirthDate, updateInterests } from '@entities/profile'
import type { Profile } from '@entities/profile'

vi.mock('@entities/profile', async () => {
  const actual = await vi.importActual<typeof import('@entities/profile')>('@entities/profile')
  return {
    ...actual,
    getProfile: vi.fn(),
    updateBirthDate: vi.fn(),
    updateInterests: vi.fn(),
  }
})

const getProfileMock = vi.mocked(getProfile)
const updateBirthDateMock = vi.mocked(updateBirthDate)
const updateInterestsMock = vi.mocked(updateInterests)

const scienceId = '11111111-1111-4111-8111-111111111111'
const sportId = '22222222-2222-4222-8222-222222222222'
const artId = '33333333-3333-4333-8333-333333333333'

const baseProfile: Profile = {
  birthDate: '1995-05-10',
  age: 30,
  zodiacSign: 'taurus',
  topics: [
    { id: scienceId, name: 'Наука', isSelected: true },
    { id: sportId, name: 'Спорт', isSelected: false },
    { id: artId, name: 'Искусство', isSelected: false },
  ],
}

function renderForm() {
  const onBirthSaved = vi.fn()
  const onInterestsSaved = vi.fn()
  render(<ProfileForm onBirthSaved={onBirthSaved} onInterestsSaved={onInterestsSaved} />)
  return { onBirthSaved, onInterestsSaved }
}

beforeEach(() => {
  getProfileMock.mockReset()
  updateBirthDateMock.mockReset()
  updateInterestsMock.mockReset()
})

afterEach(() => {
  cleanup()
})

describe('ProfileForm', () => {
  it('показывает загрузку и профиль без собственного диалога и заголовка', async () => {
    getProfileMock.mockResolvedValue(baseProfile)
    renderForm()

    expect(screen.getByRole('status').textContent).toContain('Загрузка профиля')
    expect(screen.queryByRole('dialog')).toBeNull()
    expect(screen.queryByText('Мой профиль')).toBeNull()

    expect(await screen.findByText('30 лет')).toBeTruthy()
    expect(screen.getByText('Телец')).toBeTruthy()
    expect(screen.getByLabelText('Дата рождения')).toBeTruthy()
    expect(screen.getByRole('checkbox', { name: 'Наука' })).toHaveProperty('checked', true)
    expect(screen.getByRole('checkbox', { name: 'Спорт' })).toHaveProperty('checked', false)
  })

  it('показывает ошибку загрузки и безопасно повторяет чтение', async () => {
    getProfileMock
      .mockRejectedValueOnce(new ApiError('network', 'Нет сети'))
      .mockResolvedValueOnce(baseProfile)
    renderForm()

    const alert = await screen.findByRole('alert')
    expect(alert.textContent).toContain('Нет связи с сервером')
    fireEvent.click(screen.getByRole('button', { name: 'Повторить' }))

    expect(await screen.findByText('30 лет')).toBeTruthy()
    expect(getProfileMock).toHaveBeenCalledTimes(2)
    expect(updateBirthDateMock).not.toHaveBeenCalled()
  })

  it('не отправляет некорректную дату рождения и показывает понятную ошибку', async () => {
    getProfileMock.mockResolvedValue(baseProfile)
    renderForm()

    const input = await screen.findByLabelText('Дата рождения')
    const button = screen.getByRole('button', { name: 'Сохранить дату' })
    expect(button).toHaveProperty('disabled', true)

    fireEvent.change(input, { target: { value: '2999-12-31' } })
    expect(button).toHaveProperty('disabled', false)
    fireEvent.click(button)
    expect((await screen.findByRole('alert')).textContent).toContain('в будущем')
    expect(updateBirthDateMock).not.toHaveBeenCalled()

    const tooYoung = `${new Date().getUTCFullYear() - 3}-01-01`
    fireEvent.change(input, { target: { value: tooYoung } })
    fireEvent.click(button)
    expect((await screen.findByRole('alert')).textContent).toContain('6 лет')
    expect(updateBirthDateMock).not.toHaveBeenCalled()
  })

  it('сохраняет дату, обновляет возраст и знак и вызывает onBirthSaved', async () => {
    const updated: Profile = {
      ...baseProfile,
      birthDate: '1990-01-01',
      age: 36,
      zodiacSign: 'capricorn',
    }
    getProfileMock.mockResolvedValue(baseProfile)
    updateBirthDateMock.mockResolvedValue(updated)
    const { onBirthSaved, onInterestsSaved } = renderForm()

    const input = await screen.findByLabelText('Дата рождения')
    fireEvent.change(input, { target: { value: '1990-01-01' } })
    fireEvent.click(screen.getByRole('button', { name: 'Сохранить дату' }))

    expect(await screen.findByText('36 лет')).toBeTruthy()
    expect(screen.getByText('Козерог')).toBeTruthy()
    expect(screen.getByText('Дата рождения сохранена.')).toBeTruthy()
    expect(updateBirthDateMock).toHaveBeenCalledWith('1990-01-01')
    expect(onBirthSaved).toHaveBeenCalledTimes(1)
    expect(onInterestsSaved).not.toHaveBeenCalled()
    expect(input).toHaveProperty('value', '1990-01-01')
  })

  it('не отправляет дату дважды при повторном нажатии', async () => {
    getProfileMock.mockResolvedValue(baseProfile)
    updateBirthDateMock.mockReturnValue(new Promise<Profile>(() => {}))
    renderForm()

    const input = await screen.findByLabelText('Дата рождения')
    fireEvent.change(input, { target: { value: '1990-01-01' } })
    const button = screen.getByRole('button', { name: 'Сохранить дату' })
    fireEvent.click(button)
    fireEvent.click(button)

    expect(updateBirthDateMock).toHaveBeenCalledTimes(1)
    expect(button).toHaveProperty('disabled', true)
  })

  it('сохраняет введенную дату при ошибке и перечитывает профиль', async () => {
    getProfileMock.mockResolvedValue(baseProfile)
    updateBirthDateMock.mockRejectedValue(new ApiError('network', 'Нет сети'))
    const { onBirthSaved } = renderForm()

    const input = await screen.findByLabelText('Дата рождения')
    fireEvent.change(input, { target: { value: '1990-01-01' } })
    fireEvent.click(screen.getByRole('button', { name: 'Сохранить дату' }))

    expect((await screen.findByRole('alert')).textContent).toContain('Нет связи с сервером')
    await waitFor(() => expect(getProfileMock).toHaveBeenCalledTimes(2))
    expect(input).toHaveProperty('value', '1990-01-01')
    expect(screen.getByText('30 лет')).toBeTruthy()
    expect(onBirthSaved).not.toHaveBeenCalled()
  })

  it('при неоднозначном сбое принимает сохраненное состояние после перечитывания', async () => {
    const updated: Profile = {
      ...baseProfile,
      birthDate: '1990-01-01',
      age: 36,
      zodiacSign: 'capricorn',
    }
    getProfileMock.mockResolvedValueOnce(baseProfile).mockResolvedValueOnce(updated)
    updateBirthDateMock.mockRejectedValue(new ApiError('network', 'Обрыв'))
    const { onBirthSaved } = renderForm()

    const input = await screen.findByLabelText('Дата рождения')
    fireEvent.change(input, { target: { value: '1990-01-01' } })
    fireEvent.click(screen.getByRole('button', { name: 'Сохранить дату' }))

    expect(await screen.findByText('Дата рождения сохранена.')).toBeTruthy()
    expect(screen.getByText('36 лет')).toBeTruthy()
    expect(onBirthSaved).toHaveBeenCalledTimes(1)
  })

  it('отправляет полный выбор тем и вызывает onInterestsSaved', async () => {
    const updated: Profile = {
      ...baseProfile,
      topics: baseProfile.topics.map((topic) => ({
        ...topic,
        isSelected: topic.id === scienceId || topic.id === sportId,
      })),
    }
    getProfileMock.mockResolvedValue(baseProfile)
    updateInterestsMock.mockResolvedValue(updated)
    const { onBirthSaved, onInterestsSaved } = renderForm()

    const sport = await screen.findByRole('checkbox', { name: 'Спорт' })
    fireEvent.click(sport)
    fireEvent.click(screen.getByRole('button', { name: 'Сохранить интересы' }))

    await waitFor(() => expect(onInterestsSaved).toHaveBeenCalledTimes(1))
    expect(updateInterestsMock).toHaveBeenCalledWith([scienceId, sportId])
    expect(screen.getByText('Интересы сохранены.')).toBeTruthy()
    expect(screen.getByRole('checkbox', { name: 'Спорт' })).toHaveProperty('checked', true)
    expect(onBirthSaved).not.toHaveBeenCalled()
  })

  it('требует хотя бы одну тему и не отправляет пустой выбор', async () => {
    getProfileMock.mockResolvedValue(baseProfile)
    renderForm()

    const science = await screen.findByRole('checkbox', { name: 'Наука' })
    fireEvent.click(science)
    fireEvent.click(screen.getByRole('button', { name: 'Сохранить интересы' }))

    expect((await screen.findByRole('alert')).textContent).toContain('Выберите хотя бы одну тему')
    expect(updateInterestsMock).not.toHaveBeenCalled()
  })

  it('игнорирует запоздалый ответ после закрытия формы', async () => {
    let resolveUpdate: (profile: Profile) => void = () => {}
    getProfileMock.mockResolvedValue(baseProfile)
    updateBirthDateMock.mockReturnValue(new Promise<Profile>((resolve) => {
      resolveUpdate = resolve
    }))
    const { onBirthSaved } = renderForm()

    const input = await screen.findByLabelText('Дата рождения')
    fireEvent.change(input, { target: { value: '1990-01-01' } })
    fireEvent.click(screen.getByRole('button', { name: 'Сохранить дату' }))
    cleanup()
    resolveUpdate({ ...baseProfile, birthDate: '1990-01-01' })
    await Promise.resolve()
    expect(onBirthSaved).not.toHaveBeenCalled()
  })
})
