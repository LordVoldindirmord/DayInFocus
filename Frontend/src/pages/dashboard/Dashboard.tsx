import { useEffect, useRef, useState, type ReactNode } from 'react'
import { CalendarDays, ChevronLeft, ChevronRight, LogOut, Newspaper, Sparkles, UserRound, X } from 'lucide-react'
import { NewsFeed } from '@widgets/news'
import { Games } from '@widgets/games'
import { Planner } from '@widgets/planner'
import { DailyBanner } from '@widgets/daily'
import { ProfileForm } from '@features/profile'
import type { CurrentUser } from '@entities/session'
import { day, today } from '@shared/data'
import styles from './Dashboard.module.scss'

const sections = [
  { id: 'day', text: 'Мой день', Icon: CalendarDays },
  { id: 'news', text: 'Новости', Icon: Newspaper },
  { id: 'games', text: 'Развлечения', Icon: Sparkles },
] as const

function readLocation() {
  const date = new URLSearchParams(location.search).get('date')
  const view = sections.find(item => '#' + item.id === location.hash)?.id ?? 'day'
  return { date: day(date) ? date : today(), view }
}

type Location = ReturnType<typeof readLocation>

function move(date: string, delta: number) {
  const time = new Date(date)
  time.setUTCDate(time.getUTCDate() + delta)
  return time.toISOString().slice(0, 10)
}

interface Props {
  brand: ReactNode
  theme: ReactNode
  user: CurrentUser
  onLogout: () => void
  leaving: boolean
  logoutError: string
}

export function Dashboard({ brand, theme, user, onLogout, leaving, logoutError }: Props) {
  const [{ date, view }, setPage] = useState(readLocation)
  const [news, refreshNews] = useState(0)
  const [daily, refreshDaily] = useState(0)
  const [profile, setProfile] = useState(false)
  const [savingProfile, setSavingProfile] = useState(false)
  const dialog = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const back = () => setPage(readLocation())
    window.addEventListener('popstate', back)
    return () => window.removeEventListener('popstate', back)
  }, [])
  useEffect(() => {
    document.title = (sections.find(s => s.id === view)?.text ?? 'Мой день') + ' · DayInFocus'
  }, [view])
  useEffect(() => {
    if (profile) dialog.current?.showModal()
  }, [profile])

  function navigate(next: Location) {
    if (!day(next.date) || (next.view === view && next.date === date)) return
    const url = new URL('/', location.origin)
    url.searchParams.set('date', next.date)
    url.hash = next.view === 'day' ? '' : next.view
    history.pushState(null, '', url)
    setPage(next)
  }

  function select(date: string) { navigate({ date, view }) }
  const openProfile = () => setProfile(true)
  const current = new Date(date)
  const dateLabel = current.toLocaleDateString('ru', {
    day: 'numeric', month: 'long', year: date.slice(0, 4) === today().slice(0, 4) ? undefined : 'numeric',
    timeZone: 'UTC',
  })
  const weekday = current.toLocaleDateString('ru', { weekday: 'long', timeZone: 'UTC' })
  return <>
    <header className={styles.top}>
      <div className={styles.bar}>
        {brand}
        <nav aria-label="Разделы кабинета">
          {sections.map(({ id, text, Icon }) =>
            <button key={id} onClick={() => navigate({ date, view: id })}
              aria-current={view === id ? 'page' : undefined}>
              <Icon size={18} />{text}
            </button>)}
        </nav>
        <div className={styles.tools}>
          {theme}
          <button className={styles.profile} onClick={openProfile} aria-label="Мой профиль" title="Мой профиль">
            <span><UserRound size={19} /></span>
            <b>{user.userName || 'Профиль'}</b>
          </button>
          <button className="icon" aria-label="Выйти" title="Выйти" onClick={onLogout} disabled={leaving}><LogOut size={18} /></button>
        </div>
      </div>
    </header>
    <main className={styles.main} data-view={view}>
      {logoutError && <p role="alert" className="error">{logoutError}</p>}
      <div className={styles.heading} hidden={view === 'news'}>
        <h1 aria-live="polite">
          <time dateTime={date}>{dateLabel}</time>
          <span>{weekday}</span>
        </h1>
        <div className={styles.days}>
          <button className="icon" aria-label="Предыдущий день" disabled={date === '0001-01-01'}
            onClick={() => select(move(date, -1))}><ChevronLeft size={20} /></button>
          <button onClick={() => select(today())} disabled={date === today()}>Сегодня</button>
          <button className="icon" aria-label="Следующий день" disabled={date === '9999-12-31'}
            onClick={() => select(move(date, 1))}><ChevronRight size={20} /></button>
        </div>
      </div>
      <div className={styles.layout}>
        <div className={styles.column} hidden={view === 'news'}>
          <DailyBanner date={date} revision={daily} onProfile={openProfile} />
          <div hidden={view !== 'day'}>
            <Planner date={date} onDate={select} />
          </div>
          <Games date={date} />
        </div>
        <div className={styles.news} hidden={view === 'games'}>
          <NewsFeed revision={news} onProfile={openProfile} />
        </div>
      </div>
    </main>
    {(profile || savingProfile) && <dialog className={'panel ' + styles.dialog} ref={dialog} onClose={() => setProfile(false)}
      aria-labelledby="profile-title">
      <div>
        <h2 id="profile-title">Мой профиль</h2>
        <button className="icon" aria-label="Закрыть профиль" onClick={() => dialog.current?.close()}><X /></button>
      </div>
      <ProfileForm onBusy={setSavingProfile} onBirthSaved={() => refreshDaily(n => n + 1)}
        onInterestsSaved={() => refreshNews(n => n + 1)} />
    </dialog>}
  </>
}
