// @vitest-environment jsdom
import { StrictMode } from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { AuthPage } from '@pages/auth'
import { validatePassword } from '@entities/session'

const id = '11111111-1111-4111-8111-111111111111'
const selection = {
  requiresInterestSelection: true, topics: [{ id, name: 'Наука', isSelected: false }],
  login: null, role: null, onboardingToken: 'test-only',
}
const reply = (data: unknown, status = 200, description = '') =>
  Response.json({ data, description, isSuccess: status === 200 }, { status })
const fetcher = vi.fn<(request: Request) => Promise<Response>>()
const ready = vi.fn()
function open(url = '/') {
  history.replaceState(null, '', url)
  render(<StrictMode><AuthPage onAuthenticated={ready} /></StrictMode>)
}
const fill = (name: RegExp, value: string) => fireEvent.change(screen.getByLabelText(name), { target: { value } })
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
  history.replaceState(null, '', '/')
})

it('подтверждает ссылку один раз, исключает пустой выбор, запрашивает вход при 401', async () => {
  fetcher.mockResolvedValueOnce(reply(selection)).mockResolvedValueOnce(reply(null, 401))
  open('/confirm-email?userId=' + id + '&token=a%2Bb%252F%3D')
  await screen.findByText('Наука')
  expect(location.search).toBe('')
  expect(fetcher).toHaveBeenCalledTimes(1)
  expect(await fetcher.mock.calls[0]![0].json()).toEqual({ userId: id, token: 'a+b%2F=' })
  click('Открыть мой день')
  expect(screen.getByRole('alert').textContent).toContain('Выберите')
  fireEvent.click(screen.getByRole('checkbox'))
  click('Открыть мой день')
  await screen.findByText(/Время выбора тем/)
  expect(await fetcher.mock.calls[1]![0].json()).toEqual({ onboardingToken: 'test-only', topicIds: [id] })
  expect(ready).not.toHaveBeenCalled()
})

it('после потери ссылки восстановления предлагает новое письмо', async () => {
  open('/reset-password?userId=' + id)
  expect(await screen.findByText(/Ссылка неполная/)).toBeTruthy()
  expect(location.search).toBe('')
  expect(fetcher).not.toHaveBeenCalled()
})

it('различает блокировку и неподтвержденный адрес, короткий пароль разрешен при входе', async () => {
  fetcher.mockResolvedValueOnce(reply(null, 403, 'Учетная запись заблокирована'))
    .mockResolvedValueOnce(reply(null, 403, 'Email не подтвержден. Проверьте почту'))
  open()
  fill(/Логин/, 'person')
  fill(/Пароль/, 'x')
  click('Войти')
  await screen.findByText(/заблокирована/)
  click('Войти')
  await screen.findByText('Запросить письмо')
  expect(ready).not.toHaveBeenCalled()
})

it('не повторяет регистрацию созданного аккаунта без письма', async () => {
  fetcher.mockResolvedValueOnce(reply({ accountCreated: true, confirmationEmailSent: false, retryAfterSeconds: 40 }))
  open()
  click('Создать аккаунт')
  fill(/Логин/, 'person')
  fill(/Электронная/, 'person@example.test')
  const value = 'Aa!4' + crypto.randomUUID()
  fill(/^Пароль/, value)
  fill(/Повторите/, value)
  click('Зарегистрироваться')
  await screen.findByText(/Письмо не отправлено.*40/)
  expect(screen.queryByText('Зарегистрироваться')).toBeNull()
  expect(fetcher).toHaveBeenCalledTimes(1)
})

it('проверяет требования к новому паролю', () => {
  for (const v of ['aaAA1!', 'abcdefgh1!', 'ABCDEF12!', 'Abcdefgh!', 'Abcdefg1'])
    expect(validatePassword(v, v)).not.toBe('')
  expect(validatePassword('Abcdefg1!', 'Abcdefg2!')).toContain('не совпадают')
})

it('показывает ошибки регистрации под соответствующими полями', async () => {
  open()
  click('Создать аккаунт')
  click('Зарегистрироваться')

  const login = screen.getByLabelText('Логин')
  const email = screen.getByLabelText('Электронная почта')
  const password = screen.getByLabelText('Пароль')
  const repeat = screen.getByLabelText('Повторите пароль')
  for (const [field, message] of [
    [login, 'Введите логин.'],
    [email, 'Введите адрес электронной почты.'],
    [password, 'Введите пароль.'],
    [repeat, 'Повторите пароль.'],
  ] as const) {
    expect(field.getAttribute('aria-invalid')).toBe('true')
    const errorId = field.getAttribute('aria-describedby')!.split(' ')[0]!
    expect(document.getElementById(errorId)?.textContent).toBe(message)
  }
  expect(document.activeElement).toBe(login)
  expect(fetcher).not.toHaveBeenCalled()

  fill(/^Логин$/, 'person')
  fill(/^Электронная почта$/, 'person@example.test')
  fill(/^Пароль$/, 'Aa!23456')
  fill(/^Повторите пароль$/, 'Aa!23456')
  const description = 'Количество разных символов в пароле должно быть не меньше 9.'
  fetcher.mockResolvedValueOnce(Response.json({ Description: description }, { status: 400 }))
  click('Зарегистрироваться')
  const serverError = await screen.findByText(description)
  expect(password.getAttribute('aria-describedby')?.split(' ')).toContain(serverError.id)
  expect(document.activeElement).toBe(password)
})

it('не сообщает об авторизации при потере временного токена', async () => {
  fetcher.mockResolvedValueOnce(reply({ ...selection, onboardingToken: null }))
  open()
  fill(/Логин/, 'person')
  fill(/Пароль/, 'x')
  click('Войти')
  await waitFor(() => expect(screen.getByRole('alert').textContent).toContain('Войдите снова'))
  expect(ready).not.toHaveBeenCalled()
})
