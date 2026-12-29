import { useState } from 'react'
import { CircleHelp, ThumbsDown, ThumbsUp } from 'lucide-react'
import { articleLink, type Article } from '@entities/news'
import s from './News.module.scss'

const modes = { live: 'Из ленты', cached: 'Из кеша', sample: 'Демонстрационный снимок' }
export function Story({ item, locked, rate }: {
  item: Article; locked: boolean; rate: (vote: boolean) => void
}) {
  const [open, setOpen] = useState(false)
  const href = articleLink(item.url)
  const why = item.reason
  const score = (n: number) => n.toFixed(2).replace('.', ',')
  const canRate = item.canRate && item.dataMode !== 'sample'
  return <article className={s.article}>
    <div className={s.info}>
      <strong>{item.topicName}</strong>
      {item.publishedAt && <time dateTime={item.publishedAt}>
        {new Date(item.publishedAt).toLocaleString('ru', { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' })}
      </time>}
    </div>
    <h3>{href ? <a href={href} target="_blank" rel="noopener noreferrer">{item.title}</a> : item.title}</h3>
    <p className="muted">{item.sourceName} · {modes[item.dataMode]}</p>
    <div className={s.actions}>
      {canRate ? [true, false].map(vote => {
        const Icon = vote ? ThumbsUp : ThumbsDown
        const chosen = item.isInteresting === vote
        return <button key={String(vote)} aria-pressed={chosen} aria-disabled={locked || chosen}
          onClick={() => { if (!locked && !chosen) rate(vote) }}>
          <Icon size={16} fill={chosen ? 'currentColor' : 'none'} />{vote ? 'Интересно' : 'Неинтересно'}
        </button>
      }) : <span>Оценки недоступны</span>}
      <button title="Почему эта новость?" aria-label="Почему эта новость?" aria-expanded={open}
        onClick={() => setOpen(!open)}><CircleHelp size={18} /></button>
    </div>
    {open && <div className={s.reason}>
      <b>Почему эта новость?</b>
      <p>{why.summary}</p>
      <details>
        <summary>Итоговый балл {score(why.score)}</summary>
        <p>{why.isSelectedTopic ? 'Выбранная тема' : 'Вне интересов'} · Бонус {score(why.interestBonus)} · Поправка {score(why.feedbackWeight)}</p>
      </details>
    </div>}
  </article>
}
