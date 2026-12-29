import { array, bool, nullable, num, oneOf, request, shape, str, uuid, type Validated } from '@shared/data'

const role = nullable(oneOf('user', 'admin'))
const currentUser = shape({ userName: nullable(str), role })
const topic = shape({ id: uuid, name: str, isSelected: bool })
const session = shape({
  requiresInterestSelection: bool,
  topics: array(topic),
  onboardingToken: nullable(str),
  role,
  login: nullable(str),
})
const registration = shape({
  accountCreated: bool, confirmationEmailSent: bool, retryAfterSeconds: nullable(num),
})

export type CurrentUser = Validated<typeof currentUser>
export type LoginResult = Validated<typeof session>
export type LinkParams = { userId: string; token: string }
export const getMe = (signal?: AbortSignal) =>
  request('/api/account/me', { signal, validate: currentUser })

const post = <T>(path: string, validate: (v: unknown) => v is T, json?: unknown) =>
  request('/api/auth/' + path, { method: 'POST', validate, json })

export const register = (login: string, email: string, password: string, confirmPassword: string) =>
  post('register', registration, { login, email, password, confirmPassword })
export const login = (loginOrEmail: string, password: string, rememberMe: boolean) =>
  post('login', session, { loginOrEmail, password, rememberMe })
export const confirmEmail = (params: LinkParams) => post('confirm-email', session, params)
export const complete = (onboardingToken: string, topicIds: string[]) =>
  post('complete-onboarding', session, { onboardingToken, topicIds })
export const resend = (email: string) => post('resend-confirmation', bool, { email })
export const forgot = (email: string) => post('forgot-password', bool, { email })
export const reset = (params: LinkParams, newPassword: string, confirmNewPassword: string) =>
  post('reset-password', bool, { ...params, newPassword, confirmNewPassword })
export const logout = () => post('logout', bool)

export function validatePassword(password: string, confirmation: string) {
  if (password.length < 8 || !/[a-z]/.test(password) || !/[A-Z]/.test(password) ||
      !/[0-9]/.test(password) || !/[^\p{L}\p{N}\s]/u.test(password)) return 'Проверьте требования к паролю.'
  return password === confirmation ? '' : 'Пароли не совпадают.'
}
