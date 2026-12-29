import { useEffect, useEffectEvent, useId, useRef, useState, type ComponentProps, type FormEvent } from 'react'
import { complete, confirmEmail, forgot, login, register, resend, reset, validatePassword,
  type LinkParams, type LoginResult } from '@entities/session'
import { ApiError } from '@shared/api'
import { errorText, uncertain, uuid } from '@shared/data'
import styles from './AuthPage.module.scss'

const titles = {
  login: 'С возвращением', register: 'Создать аккаунт', forgot: 'Восстановить доступ',
  resend: 'Подтверждение почты', reset: 'Новый пароль', topics: 'Что вам интересно?',
  confirm: 'Подтверждаем почту…',
}
type Screen = keyof typeof titles
const actions = {
  login: 'Войти', register: 'Зарегистрироваться', forgot: 'Получить ссылку',
  resend: 'Запросить письмо', reset: 'Сохранить пароль', topics: 'Открыть мой день',
}

function initialScreen(): Screen {
  if (location.pathname === '/confirm-email') return 'confirm'
  if (location.pathname === '/reset-password') return 'reset'
  return 'login'
}

const invalidLink = 'Ссылка неполная или устарела. Запросите новое письмо.'
const expired = 'Время выбора тем истекло. Войдите снова.'

type FieldName = 'login' | 'email' | 'password' | 'repeat'
type FieldErrors = Partial<Record<FieldName, string>>

function AuthField({ caption, problem, hint, ...input }: ComponentProps<'input'> & {
  caption: string; problem?: string; hint?: string
}) {
  const id = useId()
  const describedBy = [problem && id + '-error', hint && id + '-hint'].filter(Boolean).join(' ')
  return <div className={styles.fieldGroup}>
    <label htmlFor={id}>{caption}</label>
    <input {...input} id={id} className="field" aria-invalid={problem ? true : undefined}
      aria-describedby={describedBy || undefined} />
    {problem && <small id={id + '-error'} className="error" role="alert">{problem}</small>}
    {hint && <small id={id + '-hint'} className="muted">{hint}</small>}
  </div>
}

function registrationErrors(description: string) {
  const fields: FieldErrors = {}
  const other: string[] = []
  for (const message of description.split('; ').filter(Boolean)) {
    const name = /подтверждение пароля|пароли не совпадают|confirmPassword/i.test(message) ? 'repeat'
      : /парол|минимум \d+ символов|\bpassword\b/i.test(message) ? 'password'
      : /email|электронн.*почт/i.test(message) ? 'email'
      : /login|логин/i.test(message) ? 'login' : undefined
    if (name) fields[name] = [fields[name], message].filter(Boolean).join('. ')
    else other.push(message)
  }
  return { fields, message: other.join('; ') }
}

export function AuthPage({ onAuthenticated }: { onAuthenticated: () => void }) {
  const [screen, setScreen] = useState(initialScreen)
  const [email, setEmail] = useState('')
  const [selection, setSelection] = useState<LoginResult>()
  const [message, setMessage] = useState('')
  const [error, setError] = useState(history.state?.selecting ? 'Выбор тем прерван. Войдите снова.' : '')
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({})
  const [busy, setBusy] = useState(false)
  const locked = useRef(false)
  const link = useRef<LinkParams | null>(null)
  const parsed = useRef(false)

  function show(next: Screen, notice = '', problem = '') {
    if (next !== 'reset') link.current = null
    if (next !== 'topics') setSelection(undefined)
    setScreen(next)
    setMessage(notice)
    setError(problem)
    setFieldErrors({})
    if (next === 'topics') history.replaceState({ selecting: true }, '', '/')
    if (next === 'login' && (initialScreen() !== 'login' || history.state?.selecting)) history.replaceState(null, '', '/')
  }

  function accept(result: LoginResult) {
    if (!result.requiresInterestSelection) {
      onAuthenticated()
      return
    }
    if (!result.onboardingToken || !result.topics.length) {
      show('login', '', 'Не удалось получить выбор тем. Войдите снова.')
      return
    }
    setSelection(result)
    show('topics', 'Выберите хотя бы одну тему для новостей. Позже выбор можно изменить в профиле.')
  }

  useEffect(() => {
    if (!selection) return
    const timer = setTimeout(() => {
      if (!locked.current) show('login', '', expired)
    }, 600000)
    return () => clearTimeout(timer)
  }, [selection])

  const confirmed = useEffectEvent(accept)
  useEffect(() => {
    if (parsed.current || initialScreen() === 'login') return
    parsed.current = true
    const params = new URLSearchParams(location.search)
    history.replaceState(null, '', location.pathname)
    const userId = params.get('userId')
    const token = params.get('token')
    const confirming = initialScreen() === 'confirm'
    if (!uuid(userId) || !token?.trim() || token.length > 512) {
      queueMicrotask(() => show(confirming ? 'resend' : 'forgot', '', invalidLink))
    } else if (confirming) {
      confirmEmail({ userId, token }).then(confirmed, (e: unknown) => {
        if (e instanceof ApiError && e.status === 409) show('login', 'Почта уже подтверждена. Войдите в аккаунт.')
        else if (e instanceof ApiError && [400, 404].includes(e.status ?? 0)) show('resend', '', invalidLink)
        else show('login', '', 'Не удалось проверить подтверждение. ' + errorText(e))
      })
    } else link.current = { userId, token }
  }, [])

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (locked.current) return
    const formElement = event.currentTarget
    const form = new FormData(formElement)
    const field = (name: string) => String(form.get(name) ?? '')
    const address = field('email').trim()
    const user = field('login').trim()
    const password = field('password')
    const repeat = field('repeat')
    setError('')
    setFieldErrors({})
    const problems: FieldErrors = {}
    function showFieldErrors(errors: FieldErrors) {
      setFieldErrors(errors)
      const firstInvalid = Object.keys(errors)[0]
      if (firstInvalid) formElement.querySelector<HTMLInputElement>('input[name="' + firstInvalid + '"]')?.focus()
    }

    if (screen === 'register') {
      if (!user) problems.login = 'Введите логин.'
      else if (!/^[a-zA-Z0-9_-]{1,256}$/.test(user))
        problems.login = 'Используйте латинские буквы, цифры, дефис или подчеркивание. Максимум 256 символов.'
    }
    if (['register', 'resend', 'forgot'].includes(screen)) {
      if (!address) problems.email = 'Введите адрес электронной почты.'
      else if (address.length > 256 || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(address))
        problems.email = 'Введите корректный адрес, например name@example.com.'
    }
    if (screen === 'register' || screen === 'reset') {
      const problem = validatePassword(password, password)
      if (problem) problems.password = problem
      if (!repeat) problems.repeat = 'Повторите пароль.'
      else if (password !== repeat) problems.repeat = 'Пароли не совпадают.'
    }
    if (Object.keys(problems).length) {
      showFieldErrors(problems)
      return
    }
    if (address) setEmail(address)
    locked.current = true
    setBusy(true)
    try {
      if (screen === 'login') {
        if (!user || !password) return setError('Укажите логин или почту и пароль.')
        accept(await login(user, password, form.has('remember')))
      } else if (screen === 'register') {
        const result = await register(user, address, password, repeat)
        if (!result.accountCreated) return setError('Аккаунт не создан. Проверьте данные.')
        const delay = result.retryAfterSeconds
        show('resend', 'Аккаунт создан. ' + (result.confirmationEmailSent
          ? 'Откройте ссылку из письма, чтобы выбрать интересы.' : 'Письмо не отправлено.') +
          (delay ? ' Повторный запрос через ' + delay + ' с.' : ''))
      } else if (screen === 'topics') {
        const ids = [...new Set(form.getAll('topic').map(String))]
        if (!selection?.onboardingToken) return show('login', '', expired)
        if (!ids.length || ids.length > 100 || ids.some(id => !uuid(id) || !selection.topics.some(t => t.id === id)))
          return setError('Выберите от 1 до 100 тем.')
        accept(await complete(selection.onboardingToken, ids))
      } else if (screen === 'reset') {
        if (!link.current) return show('forgot', '', invalidLink)
        if (await reset(link.current, password, repeat)) show('login', 'Пароль изменен. Войдите с новым паролем.')
        else show('forgot', '', invalidLink)
      } else if (screen === 'resend' || screen === 'forgot') {
        if (await (screen === 'resend' ? resend : forgot)(address))
          show('login', 'Запрос принят. Если отправка доступна, проверьте почту.')
        else setError('Не удалось принять запрос.')
      }
    } catch (e) {
      const status = e instanceof ApiError ? e.status : null
      if (screen === 'login' && status === 401) setError('Неверный логин или пароль.')
      else if (screen === 'login' && e instanceof ApiError && status === 403) {
        if (e.description?.startsWith('Email не подтвержден')) {
          if (user.includes('@')) setEmail(user)
          show('resend', 'Подтвердите почту для входа. Можно запросить новое письмо.')
        } else setError(e.description?.includes('заблокирована') ? 'Учетная запись заблокирована.' : errorText(e))
      } else if (screen === 'topics' && status === 401) show('login', '', expired)
      else if (screen === 'reset' && [400, 404, 409].includes(status ?? 0)) show('forgot', '', invalidLink)
      else if (screen === 'register' && e instanceof ApiError && (status === 400 || status === 409)) {
        const result = registrationErrors(e.description ?? '')
        showFieldErrors(result.fields)
        if (result.message || !Object.keys(result.fields).length)
          setError(result.message || (status === 409 ? 'Логин или почта уже заняты.' : errorText(e)))
      }
      else if (screen === 'register' && uncertain(e)) show('resend', '', 'Проверьте почту перед новой регистрацией. ' + errorText(e))
      else if (screen === 'topics' && uncertain(e)) show('login', '', 'Проверьте результат выбора повторным входом.')
      else if (screen === 'reset' && uncertain(e)) show('login', '', 'Ответ не получен. Попробуйте войти с новым паролем.')
      else setError(errorText(e))
    } finally {
      locked.current = false
      setBusy(false)
    }
  }

  const go = (next: Screen, text: string) =>
    <button type="button" className="link" disabled={busy} onClick={() => show(next)}>{text}</button>
  const signingIn = screen === 'login'
  const creating = screen === 'register'
  const newPassword = creating || screen === 'reset'
  return <form key={screen} className={styles.form} noValidate onSubmit={submit} aria-busy={busy}
    onChange={event => {
      if (event.target instanceof HTMLInputElement) {
        const name = event.target.name as FieldName
        if (fieldErrors[name]) setFieldErrors(previous => ({ ...previous, [name]: undefined }))
      }
    }}>
    <h1>{titles[screen]}</h1>
    {message && <p role="status" className="muted">{message}</p>}
    {(signingIn || creating) && <AuthField caption={signingIn ? 'Логин или почта' : 'Логин'}
      name="login" autoComplete="username" required maxLength={256} problem={fieldErrors.login} />}
    {(creating || screen === 'forgot' || screen === 'resend') && <AuthField caption="Электронная почта"
      type="email" name="email" autoComplete="email" defaultValue={email} required maxLength={256} problem={fieldErrors.email} />}
    {(signingIn || newPassword) && <AuthField caption="Пароль" type="password" name="password"
      autoComplete={signingIn ? 'current-password' : 'new-password'} problem={fieldErrors.password}
      hint={newPassword ? 'От 8 символов, строчная (a) и прописная (A) латинские буквы, цифра и специальный символ.' : undefined} />}
    {newPassword && <AuthField caption="Повторите пароль" type="password" name="repeat"
      autoComplete="new-password" problem={fieldErrors.repeat} />}
    {signingIn && <div className={styles.row}>
      <label className={styles.option}><input type="checkbox" name="remember" />Запомнить меня</label>
      {go('forgot', 'Забыли пароль?')}
    </div>}
    {screen === 'topics' && <div className={styles.topics}>
      {selection?.topics.map(t => <label key={t.id} className={styles.option}>
        <input type="checkbox" name="topic" value={t.id} defaultChecked={t.isSelected} disabled={busy} />{t.name}
      </label>)}
    </div>}
    {error && <p role="alert" className="error">{error}</p>}
    {screen !== 'confirm' && <>
      <button type="submit" className="primary" disabled={busy}>{busy ? 'Подождите…' : actions[screen]}</button>
      {signingIn ? <div className={styles.row}><span className="muted">Впервые здесь?</span>{go('register', 'Создать аккаунт')}</div>
        : go('login', 'Вернуться ко входу')}
    </>}
  </form>
}
