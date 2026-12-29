import { useId, type CSSProperties } from 'react'
import { CircleX, Dices, LoaderCircle, RefreshCw } from 'lucide-react'
import { getLastDice, rollDice } from '@entities/entertainment'
import { eventTime, useGame } from './useGame'
import { errorText } from '@shared/data'
import styles from './DiceTile.module.scss'

const pipLayout: Record<number, readonly number[]> = {
  1: [4],
  2: [0, 8],
  3: [0, 4, 8],
  4: [0, 2, 6, 8],
  5: [0, 2, 4, 6, 8],
  6: [0, 2, 3, 5, 6, 8],
}

const faces = [
  { value: 1, x: 0, y: 0 },
  { value: 2, x: 0, y: 90 },
  { value: 3, x: 90, y: 0 },
  { value: 4, x: -90, y: 0 },
  { value: 5, x: 0, y: -90 },
  { value: 6, x: 0, y: 180 },
]

export function DiceTile() {
  const titleId = useId()
  const {
    last, result: activeRoll, current, pending, checking, busy, needsCheck, initialLoading,
    readFailed, error, start, handleCheck,
  } = useGame('dice', async signal => (await getLastDice(signal)).roll, rollDice)
  const displayRoll = busy ? null : activeRoll
  const value = displayRoll?.value ?? null
  const face = faces.find(item => item.value === value)
  const toss = current?.phase === 'done' && !current.notice
  const orientation = {
    '--face-x': `${-(face?.x ?? 0)}deg`,
    '--face-y': `${-(face?.y ?? 0)}deg`,
  } as CSSProperties
  const caption = pending
    ? 'Бросаем кубик...'
    : checking
      ? 'Проверяем сохраненное...'
      : displayRoll
        ? `Выпало: ${displayRoll.value}`
        : 'Кубик еще не бросали.'
  const buttonText = pending
    ? 'Бросаем...'
    : checking
      ? 'Проверяем...'
      : activeRoll
        ? 'Бросить еще раз'
        : 'Бросить кубик'

  return (
    <section className={`panel ${styles.tile}`} aria-labelledby={titleId} aria-busy={busy || initialLoading || last.loading}>
      <header className={styles.header}>
        <div className={styles.heading}>
          <h2 id={titleId} className={styles.title}>Кубик</h2>
        </div>
        {displayRoll && (
          <time className={styles.badge} dateTime={displayRoll.rolledAt}>{eventTime(displayRoll.rolledAt)}</time>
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
          <p className="muted">Загружаем последний бросок...</p>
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
          <div className={styles.stage}>
            <div key={displayRoll?.id ?? 'empty'} className={styles.dieWrap} data-toss={toss} data-pending={pending}>
              <div
                className={styles.scene}
                role={displayRoll ? 'img' : undefined}
                aria-label={displayRoll ? `Кубик, выпало ${displayRoll.value}` : undefined}
                aria-hidden={displayRoll ? undefined : true}
              >
                <div className={styles.die} style={orientation} aria-hidden="true">
                  {faces.map(({ value: faceValue, x, y }) => (
                    <div className={styles.face} data-face={faceValue} key={faceValue}
                      style={{ transform: `rotateX(${x}deg) rotateY(${y}deg) translateZ(var(--die-half))` }}>
                      {(pending || value !== null) && pipLayout[faceValue]?.map(position => (
                        <span key={position} className={styles.pip}
                          style={{ gridRow: Math.floor(position / 3) + 1, gridColumn: (position % 3) + 1 }} />
                      ))}
                    </div>
                  ))}
                </div>
              </div>
              <p className={styles.caption} role="status" aria-live="polite">{caption}</p>
            </div>
          </div>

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
            <div className={styles.actions}>
              <button className="primary" type="button" onClick={start} disabled={busy || needsCheck}>
                {busy ? (
                  <LoaderCircle className={styles.spin} size={16} aria-hidden="true" />
                ) : (
                  <Dices size={16} aria-hidden="true" />
                )}
                {buttonText}
              </button>
            </div>
            <p className={styles.note}>
              Развлекательный результат. Значения могут повторяться. Последний бросок виден при выборе любой даты.
            </p>
          </div>
        </>
      )}
    </section>
  )
}
