import { useId, useState } from 'react'
import { CircleX, LoaderCircle, MoonStar, RefreshCw, Sparkles } from 'lucide-react'
import { drawTarot, getLastTarot, type TarotDraw } from '@entities/entertainment'
import { eventTime, useGame } from './useGame'
import { getApiBaseUrl } from '@shared/config'
import { errorText } from '@shared/data'
import styles from './TarotTile.module.scss'

function tarotImageUrl(imageUrl: string): string | null {
  try {
    const url = new URL(imageUrl, getApiBaseUrl())
    if (url.username || url.password) return null
    return url.protocol === 'https:' || url.protocol === 'http:' ? url.href : null
  } catch {
    return null
  }
}

function ClosedCard({ busy }: { busy: boolean }) {
  return (
    <div className={styles.closed}>
      <img
        className={`${styles.back} ${busy ? styles.backBusy : ''}`}
        src="/back.webp"
        alt="Закрытая карта Таро"
        width={300}
        height={480}
        loading="lazy"
        decoding="async"
      />
    </div>
  )
}

function TarotResult({ draw }: { draw: TarotDraw }) {
  const [failedSrc, setFailedSrc] = useState<string | null>(null)
  const src = tarotImageUrl(draw.card.imageUrl)
  const image = src && failedSrc !== src ? src : null

  return (
    <article className={styles.result}>
      <div className={styles.cardFrame}>
        {image ? (
          <img
            className={styles.cardImage}
            src={image}
            alt={`Карта Таро: ${draw.card.name}`}
            width={300}
            height={480}
            loading="lazy"
            decoding="async"
            onError={() => setFailedSrc(src)}
          />
        ) : (
          <div className={styles.imageFallback} role="img" aria-label={`Изображение карты недоступно: ${draw.card.name}`}>
            <MoonStar size={32} aria-hidden="true" />
            <span>{draw.card.name}</span>
          </div>
        )}
      </div>
      <div className={styles.info}>
        <p className={styles.label}>Выпала карта</p>
        <h3 className={styles.name}>{draw.card.name}</h3>
        <p className={styles.meaning}>{draw.card.meaning}</p>
      </div>
    </article>
  )
}

export function TarotTile({ date }: { date: string }) {
  const titleId = useId()
  const {
    last, result: activeDraw, current, pending, checking, busy, needsCheck, initialLoading,
    readFailed, error, start, handleCheck,
  } = useGame(date, async signal => (await getLastTarot(date, signal)).draw, signal => drawTarot(date, signal))
  const showDraw = !!activeDraw
  const statusText = pending ? 'Тянем карту...' : checking ? 'Проверяем сохраненное...' : null

  return (
    <section className={`panel ${styles.tile}`} aria-labelledby={titleId} aria-busy={busy || initialLoading || last.loading}>
      <header className={styles.header}>
        <div className={styles.heading}>
          <h2 id={titleId} className={styles.title}>Таро дня</h2>
        </div>
        {showDraw && activeDraw && (
          <time className={styles.badge} dateTime={activeDraw.drawnAt}>{eventTime(activeDraw.drawnAt)}</time>
        )}
      </header>
      {last.loading && last.data !== undefined && !busy && (
        <p className={styles.updating} role="status">
          <LoaderCircle className={styles.spin} size={14} aria-hidden="true" />
          Обновляем данные...
        </p>
      )}

      {initialLoading ? (
        <div className={styles.state} role="status">
          <LoaderCircle className={styles.spin} size={22} aria-hidden="true" />
          <p className="muted">Загружаем последнее вытягивание...</p>
        </div>
      ) : readFailed ? (
        <div className={styles.state} role="alert">
          <CircleX size={24} aria-hidden="true" className={styles.errorIcon} />
          <p className="error">{errorText(last.error)}</p>
          <button className="secondary" type="button" onClick={last.reload}>
            <RefreshCw size={16} aria-hidden="true" />
            Повторить
          </button>
        </div>
      ) : (
        <>
          <div className={styles.actions}>
            <button className="primary" type="button" onClick={start} aria-disabled={busy || !!needsCheck}>
              {pending ? (
                <LoaderCircle className={styles.spin} size={16} aria-hidden="true" />
              ) : (
                <Sparkles size={16} aria-hidden="true" />
              )}
              {pending ? 'Тянем карту...' : showDraw ? 'Вытянуть еще раз' : 'Вытянуть карту'}
            </button>
          </div>
          <div className={styles.stage}>
            {showDraw && activeDraw ? (
              <TarotResult key={activeDraw.id} draw={activeDraw} />
            ) : (
              <ClosedCard busy={pending} />
            )}
            {statusText && (
              <p className={styles.pending} role="status">
                <LoaderCircle className={styles.spin} size={15} aria-hidden="true" />
                {statusText}
              </p>
            )}
          </div>

          {!showDraw && !busy && (
            <p className="muted">
              Карта еще не вытянута.
            </p>
          )}

          {current?.phase === 'done' && current.notice && (
            <p className="success" role="status">{current.notice}</p>
          )}

          {error !== undefined && (
            <div className={styles.alert} role="alert">
              <CircleX size={18} aria-hidden="true" className={styles.errorIcon} />
              <div className={styles.alertBody}>
                <p className="error">{errorText(error)}</p>
                {current?.phase === 'error' && current.needsCheck && (
                  <button className="secondary" type="button" onClick={handleCheck} disabled={busy}>
                    Проверить сохраненное
                  </button>
                )}
                {current === null && last.error !== undefined && last.data !== undefined && (
                  <button className="secondary" type="button" onClick={last.reload} disabled={last.loading}>
                    <RefreshCw size={16} aria-hidden="true" />
                    Повторить
                  </button>
                )}
              </div>
            </div>
          )}

          <div className={styles.footer}>
            <p className={styles.note}>
              Развлекательный результат. Карта сохраняется за выбранный день. При новом вытягивании карта может повториться.
            </p>
          </div>
        </>
      )}
    </section>
  )
}
