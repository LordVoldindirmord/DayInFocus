import { useRef, useState, type FormEvent } from 'react'
import { Check, ChevronLeft, ChevronRight, History, Plus, X } from 'lucide-react'
import { createHabit, getDay, getHistory, setCompletion, type HabitDay } from '@entities/habit'
import { errorText, today, uncertain, useRead } from '@shared/data'
import { monthOf } from './month'
import s from './Planner.module.scss'

function Retry({ error, reload }: { error: unknown; reload: () => void }) {
  return <p role="alert" className="error">{errorText(error)} <button className="link" onClick={reload}>Обновить</button></p>
}

export function Planner({ date, onDate }: { date: string; onDate: (date: string) => void }) {
  const month = monthOf(date)
  const day = useRead(date, signal => getDay(date, signal))
  const history = useRead(month.from, signal => getHistory(month.from, month.to, signal))
  const dialog = useRef<HTMLDialogElement>(null)
  const [adding, setAdding] = useState(false)
  const [name, setName] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [saved, setSaved] = useState<HabitDay>()
  const lock = useRef(false)
  if (saved && (saved.date !== date || (!day.loading && !day.error))) setSaved(undefined)
  const habits = ((day.loading || day.error) && saved?.date === date ? saved : day.data)?.habits
  const completed = habits?.filter(h => h.isCompleted).length ?? 0
  const disabled = busy || day.loading || !!day.error
  const marks = new Map<string, Set<string>>()
  for (const mark of history.data?.completions ?? []) {
    if (!mark.isCompleted) continue
    const ids = marks.get(mark.date) ?? new Set<string>()
    ids.add(mark.habitId)
    marks.set(mark.date, ids)
  }

  function move(delta: number) {
    const days = monthOf(date, delta).days
    onDate(days[Number(date.slice(-2)) - 1] ?? days[days.length - 1]!)
  }

  async function save(item?: HabitDay['habits'][number]) {
    if (lock.current || disabled || !habits) return
    if (!item && (!name.trim() || name.trim().length > 100)) {
      setError('Введите название от 1 до 100 символов.')
      return
    }
    setError('')
    lock.current = true
    setBusy(true)
    try {
      if (item) {
        const mark = await setCompletion(item.id, date, !item.isCompleted)
        setSaved({ date, habits: habits.map(h => h.id === mark.habitId ? { ...h, isCompleted: mark.isCompleted } : h) })
      } else {
        const habit = await createHabit(name)
        setSaved({ date, habits: [...habits, { ...habit, isCompleted: false }] })
        setAdding(false)
        setName('')
      }
    } catch (e) {
      setSaved(undefined)
      if (!uncertain(e)) {
        setError(errorText(e))
        return
      }
      setError('Ответ не получен. Проверьте обновленный список перед повтором.')
      setAdding(false)
    } finally {
      day.reload()
      history.reload()
      lock.current = false
      setBusy(false)
    }
  }

  function submit(e: FormEvent) {
    e.preventDefault()
    void save()
  }
  const now = today()
  return <div className={s.planner}>
    <section className={'panel ' + s.calendar} aria-label="Календарь">
      <div className={s.head}>
        <h2>{month.label}</h2>
        <button className="icon" aria-label="Предыдущий месяц" disabled={month.from === '0001-01-01'}
          onClick={() => move(-1)}><ChevronLeft size={18} /></button>
        <button className="icon" aria-label="Следующий месяц" disabled={month.to === '9999-12-31'}
          onClick={() => move(1)}><ChevronRight size={18} /></button>
      </div>
      <div className={s.grid} key={month.from}>
        {['Пн','Вт','Ср','Чт','Пт','Сб','Вс'].map(d => <span key={d}>{d}</span>)}
        {month.days.map((d, i) => <button key={d} onClick={() => onDate(d)}
          style={i ? undefined : { gridColumnStart: month.offset + 1 }}
          aria-current={d === now ? 'date' : undefined} aria-pressed={d === date}
          aria-label={d + (marks.has(d) ? ', выполнено ' + marks.get(d)?.size : '')}>
          {i + 1}{marks.has(d) && <i />}
        </button>)}
      </div>
      {history.error != null && <Retry error={history.error} reload={history.reload} />}
      <div className={s.foot}>
        <button className="link" disabled={date === now} onClick={() => onDate(now)}>Сегодня</button>
        <button className="link" disabled={!history.data || history.loading} onClick={() => dialog.current?.showModal()}>
          <History size={17} />{history.loading ? 'Загрузка…' : 'История'}
        </button>
      </div>
      <dialog className={'panel ' + s.history} ref={dialog} aria-labelledby="history">
        <div className={s.head}>
          <h2 id="history">История за месяц</h2>
          <button className="icon" aria-label="Закрыть историю" onClick={() => dialog.current?.close()}><X /></button>
        </div>
        <p className="muted">{month.label} · Точки в календаре отмечают дни с выполненными привычками.</p>
        {!marks.size && <p>За месяц пока нет отметок.</p>}
        {month.days.filter(d => marks.has(d)).reverse().map(d =>
          <div className={s.record} key={d}>
            <button className="link" onClick={() => { dialog.current?.close(); onDate(d) }}>
              {new Date(d).toLocaleDateString('ru', { day: 'numeric', month: 'long', timeZone: 'UTC' })}
            </button>
            <div>{history.data?.habits.filter(h => marks.get(d)?.has(h.id)).map(h =>
              <p key={h.id}><Check size={16} />{h.name}</p>)}</div>
          </div>)}
      </dialog>
    </section>
    <section className={'panel ' + s.list} aria-label="Привычки">
      <div className={s.head}>
        <h2>Мои привычки</h2>
        <button className={'icon ' + s.add} aria-label={adding ? 'Отменить добавление' : 'Добавить привычку'}
          disabled={disabled} onClick={() => { setError(''); setAdding(!adding) }}>
          {adding ? <X size={20} /> : <Plus size={22} />}
        </button>
      </div>
      {adding && <form onSubmit={submit} className={s.form}>
        <input autoFocus className="field" placeholder="Например, читать 20 минут" aria-label="Название привычки"
          value={name} onChange={e => setName(e.target.value)} disabled={busy} />
        <button className="primary" aria-label="Сохранить привычку" disabled={disabled}><Check size={20} /></button>
      </form>}
      {error && <p className="error" role="alert">{error}</p>}
      {day.error != null && <>
        {saved?.date === date && <p className="success">Изменения сохранены. Список не обновлен.</p>}
        <Retry error={day.error} reload={day.reload} />
      </>}
      {(busy || day.loading) && <p role="status" className="muted">{busy ? 'Сохраняем…' : habits ? 'Обновляем…' : 'Загружаем привычки…'}</p>}
      {habits && (habits.length ? <>
        <div className={s.overview} aria-live="polite">
          <span>Выполнено</span><b>{completed} из {habits.length}</b>
          <div><i style={{ transform: 'scaleX(' + completed / habits.length + ')' }} /></div>
        </div>
        {habits.map(h => <button key={h.id} role="checkbox" aria-checked={h.isCompleted}
          aria-disabled={disabled} className={s.habit} onClick={() => save(h)}>
          <span>{h.isCompleted && <Check size={15} strokeWidth={3} />}</span>{h.name}
        </button>)}
      </> : !adding && <div className={s.empty}>
        <h3>С чего начнем?</h3>
        <p className="muted">Добавьте первую привычку и отмечайте ее в те дни, когда выполните.</p>
        <button className="secondary" disabled={disabled} onClick={() => setAdding(true)}>Добавить первую привычку</button>
      </div>)}
    </section>
  </div>
}
