import { useEffect, useLayoutEffect, useRef, useState } from 'react'
import { Moon, Sun } from 'lucide-react'
import { AuthPage } from '@pages/auth'
import { Dashboard } from '@pages/dashboard'
import { getMe, logout, type CurrentUser } from '@entities/session'
import { ApiError } from '@shared/api'
import { errorText, onUnauthorized } from '@shared/data'
import '@fontsource-variable/manrope'
import './global.scss'
import styles from './App.module.scss'

type Session = { state: 'checking' | 'guest' }
  | { state: 'failed'; message: string }
  | { state: 'ready'; user: CurrentUser }

function needsAuthPage() {
  return Boolean(history.state?.selecting) || ['/confirm-email', '/reset-password'].includes(location.pathname)
}

function Theme() {
  const [dark, setDark] = useState(() => document.documentElement.dataset.theme === 'dark')
  function toggle() {
    const theme = dark ? 'light' : 'dark'
    document.documentElement.dataset.theme = theme
    setDark(!dark)
    try { localStorage.setItem('theme', theme) } catch { /* Настройка останется до перезагрузки. */ }
  }
  return <button className="icon" role="switch" aria-label="Темная тема" aria-checked={dark}
    title={dark ? 'Включить светлую тему' : 'Включить темную тему'} onClick={toggle}>
    {dark ? <Sun size={21} key="sun" /> : <Moon size={21} key="moon" />}
  </button>
}

export function App() {
  const [session, setSession] = useState<Session>(() => ({ state: needsAuthPage() ? 'guest' : 'checking' }))
  const [attempt, setAttempt] = useState(() => needsAuthPage() ? 0 : 1)
  const [logoutError, setLogoutError] = useState('')
  const [leaving, setLeaving] = useState(false)
  const busy = useRef(false)
  const channel = useRef<BroadcastChannel | null>(null)

  // Cookie общая у вкладок. После смены сессии проверяем владельца кабинета.
  useEffect(() => {
    if (typeof BroadcastChannel === 'undefined') return
    const events = new BroadcastChannel('dayinfocus-session')
    channel.current = events
    events.onmessage = () => {
      if (!needsAuthPage() && !busy.current) check()
    }
    const restore = (event: PageTransitionEvent) => {
      if (event.persisted && !needsAuthPage()) check()
    }
    window.addEventListener('pageshow', restore)
    return () => {
      window.removeEventListener('pageshow', restore)
      events.close()
      channel.current = null
    }
  }, [])

  function check() {
    setSession({ state: 'checking' })
    setAttempt(n => n + 1)
  }

  useEffect(() => {
    if (!attempt) return
    const controller = new AbortController()
    const { signal } = controller
    getMe(signal).then(user => {
      if (!signal.aborted) setSession({ state: 'ready', user })
    }, (e: unknown) => {
      if (!signal.aborted) setSession(e instanceof ApiError && e.status === 401
        ? { state: 'guest' } : { state: 'failed', message: errorText(e) })
    })
    return () => controller.abort()
  }, [attempt])

  useLayoutEffect(() => {
    if (session.state !== 'ready') return
    return onUnauthorized(check)
  }, [session.state])

  async function signOut() {
    if (busy.current) return
    busy.current = true
    setLeaving(true)
    setLogoutError('')
    try {
      if (!await logout()) throw new Error()
      history.replaceState(null, '', '/')
      channel.current?.postMessage('changed')
      setSession({ state: 'guest' })
    } catch (e) {
      if (e instanceof ApiError && e.status === 401) setSession({ state: 'guest' })
      else {
        setLogoutError('Выход не подтвержден. ' + errorText(e))
        check()
      }
    } finally {
      busy.current = false
      setLeaving(false)
    }
  }

  const brand = <span className={styles.brand}><img src="/sunrise.svg" alt="" width="40" height="40" />DayInFocus</span>
  if (session.state === 'ready') return <Dashboard brand={brand} theme={<Theme />}
    user={session.user} onLogout={signOut} leaving={leaving} logoutError={logoutError} />

  return (
    <main className={styles.guest}>
      <div className={styles.picture} aria-hidden="true" />
      <div className={styles.account}>
        <header>{brand}<Theme /></header>
        <div className={styles.content}>
          {session.state === 'guest' && <AuthPage onAuthenticated={() => {
            if (needsAuthPage()) history.replaceState(null, '', '/')
            channel.current?.postMessage('changed')
            setLogoutError('')
            check()
          }} />}
          {session.state === 'checking' && <p role="status">Проверяем вход…</p>}
          {session.state === 'failed' && <>
            <h1>Не удалось проверить вход</h1>
            <p className="error" role="alert">{session.message}</p>
            <button className="primary" onClick={check}>Попробовать снова</button>
          </>}
        </div>
      </div>
    </main>
  )
}
