import { useRef, useState } from 'react'
import { RefreshCw, SlidersHorizontal, X } from 'lucide-react'
import { getFeed, rateArticle, resetFeed, type Feed, type Article } from '@entities/news'
import { errorText, uncertain, useRead } from '@shared/data'
import { Story } from './Story'
import s from './News.module.scss'

const states = { available: 'Доступен', unavailable: 'Недоступен', notFetched: 'Еще не загружен' }
const weight = (value: number) => (value > 0 ? '+' : '') + value.toFixed(2).replace('.', ',')

type Change = { text: string; updated: Feed; id?: string; position?: number }

function effectOf(change: Change, data: Feed) {
  if (!change.id || !change.position) return change.text
  const position = data.items.findIndex(item => item.id === change.id) + 1
  if (!position) return change.text + ' Статья вышла из подборки.'
  return change.text + (position === change.position ? ' Место не изменилось (' + position + ').'
    : ' Место в ленте изменилось с ' + change.position + ' на ' + position + '.')
}

export function NewsFeed({ revision, onProfile }: { revision: number; onProfile: () => void }) {
  const { data, error, loading, reload } = useRead(String(revision), getFeed)
  const [settings, setSettings] = useState(false)
  const [confirm, setConfirm] = useState(false)
  const [saving, setSaving] = useState(false)
  const [failure, setFailure] = useState('')
  const [change, setChange] = useState<Change>()
  const [previous, setPrevious] = useState<Feed>()
  const [version, setVersion] = useState(revision)
  const dialog = useRef<HTMLDialogElement>(null)
  const pending = useRef(false)
  if (data && previous !== data) {
    setPrevious(data)
    if (change) setChange({ ...change, updated: data })
    if (revision !== version) {
      setVersion(revision)
      const changed = data.personalization.topics.filter(t =>
        previous?.personalization.topics.some(old => old.topicId === t.topicId && old.isSelected !== t.isSelected))
      setChange({ updated: data, text: 'Интересы обновлены. ' + changed.map(t =>
        t.name + (t.isSelected ? ' теперь в интересах.' : ' больше не в интересах.')).join(' ') })
    }
  }

  const locked = loading || saving || !!error
  async function save(vote?: { item: Article; value: boolean }) {
    if (!data || locked || pending.current) return
    pending.current = true
    setSaving(true)
    setFailure('')
    setChange(undefined)
    try {
      if (vote) {
        const result = await rateArticle(vote.item.id, vote.value)
        const topic = result.topic
        const before = weight(vote.item.reason.feedbackWeight)
        const after = weight(topic.feedbackWeight)
        const text = topic.name + '. ' + (before === after ? 'Поправка осталась ' + after
          : 'Поправка изменилась с ' + before + ' до ' + after) + '.'
        const items = data.items.map(item => item.id === result.articleId
          ? { ...item, isInteresting: result.isInteresting } : item)
        const topics = data.personalization.topics.map(t => t.topicId === topic.topicId ? topic : t)
        setChange({ id: result.articleId, position: data.items.indexOf(vote.item) + 1, text,
          updated: { ...data, items, personalization: { topics } } })
      } else {
        const personalization = await resetFeed()
        const items = data.items.map(item => ({ ...item, isInteresting: null }))
        setChange({ text: 'Оценки сброшены. Выбранные интересы сохранены.', updated: { ...data, items, personalization } })
        dialog.current?.close()
      }
      reload()
    } catch (e) {
      if (uncertain(e)) {
        setFailure('Ответ не получен. Проверьте оценки после обновления.')
        reload()
      } else setFailure(errorText(e))
    } finally {
      pending.current = false
      setSaving(false)
      setConfirm(false)
    }
  }

  const feed = (loading || error) && version === revision && change ? change.updated : data
  const affected = feed?.sources.filter(source => source.state !== 'available')
  const status = <>
    {saving && <p role="status">Сохраняем…</p>}
    {loading && <p role="status">{feed ? 'Обновляем ленту…' : 'Загружаем публикации…'}</p>}
    {failure && <p role="alert" className="error">{failure}</p>}
    {error != null && <p className="error" role="alert">
      {change && 'Изменения сохранены. '}Не удалось обновить подборку. {errorText(error)} <button className="link" onClick={reload}>Повторить</button>
    </p>}
  </>
  function showSettings() {
    dialog.current?.showModal()
    setSettings(true)
  }
  return <section className={'panel ' + s.feed} aria-label="Новости для вас" tabIndex={0}>
    <div className={s.header}>
      <h2>Новости для вас</h2>
      <button className="icon" aria-label="Обновить новости" title="Обновить новости" disabled={saving || loading} onClick={reload}><RefreshCw size={17} /></button>
      <button className="icon" aria-label="Настроить ленту" title="Темы и источники" disabled={!feed} onClick={showSettings}><SlidersHorizontal size={19} /></button>
    </div>
    {!settings && status}
    {!!affected?.length && <button className="link" onClick={showSettings}>Есть проблемы с источниками ({affected.length})</button>}
    {change && feed && <p className={s.notice} role="status">
      <span>{locked ? change.text : effectOf(change, feed)}</span>
      <button className="icon" aria-label="Скрыть изменения" disabled={locked} onClick={() => setChange(undefined)}><X size={16} /></button>
    </p>}
    {feed && !feed.items.length && <p className="muted">Публикаций пока нет. Проверьте источники или обновите ленту позже.</p>}
    {feed?.items.map(item => <Story item={item} key={item.id} locked={locked} rate={value => save({ item, value })} />)}
    <dialog ref={dialog} aria-labelledby="settings" className={'panel ' + s.settings} onClose={() => { setConfirm(false); setSettings(false) }}>
      <div className={s.header}>
        <h2 id="settings">Настройки ленты</h2>
        <button className="icon" aria-label="Закрыть настройки" onClick={() => dialog.current?.close()}><X /></button>
      </div>
      {settings && status}
      <p className="muted">В начале ленты появляется по публикации каждой доступной темы. Дальше темы с большим весом встречаются чаще. Выбор темы дает бонус 0,60. Оценка меняет поправку с шагом 0,02 в пределах от −0,50 до +0,50.</p>
      {feed?.personalization.topics.map(t => <div key={t.topicId} className={s.topic}>
        <div><b>{t.name}</b><p className="muted">{t.isSelected ? 'Выбрана' : 'Не выбрана'}</p></div>
        <span>Поправка {weight(t.feedbackWeight)}</span>
      </div>)}
      <button className="link" onClick={() => { dialog.current?.close(); onProfile() }}>Изменить интересы</button>
      <h3>Источники</h3>
      {feed?.sources.map(source => <div className={s.source} key={source.id}>
        <b>{source.name} · {states[source.state]}</b>
        {source.message && <p>{source.message}</p>}
        {source.lastSuccessfulFetchAt && <p className="muted">Последнее обновление {new Date(source.lastSuccessfulFetchAt).toLocaleString('ru')}</p>}
      </div>)}
      {confirm ? <>
        <p>Все оценки исчезнут, поправки обнулятся. Выбранные интересы останутся. Продолжить?</p>
        <button className="primary" disabled={locked} onClick={() => save()}>Подтвердить сброс</button>
        <button className="secondary" disabled={saving} onClick={() => setConfirm(false)}>Отмена</button>
      </> : <button className="secondary" disabled={locked} onClick={() => setConfirm(true)}>Сбросить оценки</button>}
    </dialog>
  </section>
}
