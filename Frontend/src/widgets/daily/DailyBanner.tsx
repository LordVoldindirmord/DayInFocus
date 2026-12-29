import { useRef, useState } from 'react'
import { ChevronLeft, ChevronRight, MoonStar, Sun } from 'lucide-react'
import { getDaily, zodiacName } from '@entities/entertainment'
import { errorText, useRead } from '@shared/data'
import styles from './DailyBanner.module.scss'

interface Props {
  date: string
  revision: number
  onProfile: () => void
}

export function DailyBanner({ date, revision, onProfile }: Props) {
  const { data, error, loading, reload } = useRead(date + '/' + revision, signal => getDaily(date, signal))
  const [night, setNight] = useState(false)
  const start = useRef<{ x: number; y: number } | null>(null)
  function flip() { setNight(n => !n) }
  const sign = data?.horoscope?.zodiacSign
  return (
    <section className={styles.banner} data-night={night} aria-label="Установка дня и гороскоп"
      onTouchStart={e => {
        const point = e.touches[0]
        start.current = point ? { x: point.clientX, y: point.clientY } : null
      }}
      onTouchCancel={() => { start.current = null }}
      onTouchEnd={e => {
        const point = e.changedTouches[0]
        if (start.current && point) {
          const distance = Math.abs(start.current.x - point.clientX)
          if (distance > 68 && distance > Math.abs(start.current.y - point.clientY)) flip()
        }
        start.current = null
      }}>
      <img key={String(night)} src={night ? '/night.webp' : '/day.webp'} alt="" />
      <div className={styles.body}>
        <div className={styles.tabs}>
          <button aria-pressed={!night} onClick={() => setNight(false)}><Sun size={16} />Установка дня</button>
          <button aria-pressed={night} onClick={() => setNight(true)}><MoonStar size={16} />Гороскоп</button>
        </div>
        <div className={styles.copy} key={String(night) + date} aria-live="polite">
          {data && (!night ? <>
            <h2>{data.installation.name}</h2>
            <p>{data.installation.description}</p>
          </> : sign && data.horoscope ? <>
            <h2>{zodiacName(sign)}</h2>
            <p>{data.horoscope.text}</p>
          </> : <>
            <h2>Какой у вас знак?</h2>
            <p>Укажите дату рождения в профиле, чтобы увидеть гороскоп.</p>
            <button onClick={onProfile}>Открыть профиль</button>
          </>)}
          {loading && <p role="status">{data ? 'Обновляем…' : 'Загружаем прогноз и установку…'}</p>}
          {error != null && <p role="alert">{errorText(error)} <button onClick={reload}>Повторить</button></p>}
        </div>
        {night && data && <div className={styles.installation}>
          <h3>Установка дня · {data.installation.name}</h3>
          <p>{data.installation.description}</p>
        </div>}
        <small>Для развлечения</small>
      </div>
      <div className={styles.arrows}>
        <button className="icon" aria-label="Предыдущий слайд" onClick={flip}><ChevronLeft size={20} /></button>
        <button className="icon" aria-label="Следующий слайд" onClick={flip}><ChevronRight size={20} /></button>
      </div>
    </section>
  )
}
