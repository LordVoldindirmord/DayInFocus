import { useEffect, useId, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { Calendar, Check, CircleAlert, RefreshCw, Sparkles } from 'lucide-react'
import { ApiError } from '@shared/api'
import { errorText, today, uncertain, useRead } from '@shared/data'
import {
  getProfile,
  updateBirthDate,
  updateInterests,
  validateBirthDate,
  validateTopicIds,
  zodiacLabels,
} from '@entities/profile'
import type { Profile } from '@entities/profile'
import styles from './ProfileForm.module.scss'

export interface ProfileFormProps {
  onBusy?: (busy: boolean) => void
  onBirthSaved: () => void
  onInterestsSaved: () => void
}

type Pending = 'birth' | 'interests' | null

function sameIds(left: string[], right: string[]): boolean {
  if (left.length !== right.length) return false
  const values = new Set(left)
  return right.every((id) => values.has(id))
}

function selectedIdsOf(profile: Profile): string[] {
  return profile.topics.filter((topic) => topic.isSelected).map((topic) => topic.id)
}

function yearsText(age: number): string {
  const lastTwo = age % 100
  const last = age % 10
  if (lastTwo >= 11 && lastTwo <= 14) return `${age} лет`
  if (last === 1) return `${age} год`
  if (last >= 2 && last <= 4) return `${age} года`
  return `${age} лет`
}

function LoadingState() {
  return (
    <div className={styles.state} role="status">
      <span className={styles.spinner} aria-hidden="true" />
      <span>Загрузка профиля...</span>
    </div>
  )
}

function LoadError({ message, onRetry }: { message: string; onRetry: () => void }) {
  return (
    <div className={styles.state} role="alert">
      <span className={styles.stateIcon} aria-hidden="true">
        <CircleAlert size={20} />
      </span>
      <div className={styles.stateBody}>
        <p>{message || 'Не удалось загрузить профиль.'}</p>
        <button type="button" className={`secondary ${styles.retry}`} onClick={onRetry}>
          <RefreshCw size={16} aria-hidden="true" />
          Повторить
        </button>
      </div>
    </div>
  )
}

export function ProfileForm({ onBusy, onBirthSaved, onInterestsSaved }: ProfileFormProps) {
  const read = useRead('account-profile', getProfile)

  if (read.loading && !read.data) return <LoadingState />
  if (read.error) return <LoadError message={errorText(read.error)} onRetry={read.reload} />
  if (!read.data) return null

  return (
    <ProfileEditor
      initialProfile={read.data}
      onBusy={onBusy}
      onBirthSaved={onBirthSaved}
      onInterestsSaved={onInterestsSaved}
    />
  )
}

interface ProfileEditorProps extends ProfileFormProps {
  initialProfile: Profile
}

function ProfileEditor({ initialProfile, onBusy, onBirthSaved, onInterestsSaved }: ProfileEditorProps) {
  const [profile, setProfile] = useState(initialProfile)
  const [birthInput, setBirthInput] = useState(initialProfile.birthDate ?? '')
  const [selectedIds, setSelectedIds] = useState(() => selectedIdsOf(initialProfile))
  const [unverified, setUnverified] = useState(false)
  const [pending, setPending] = useState<Pending>(null)
  const [birthError, setBirthError] = useState<string | null>(null)
  const [birthSuccess, setBirthSuccess] = useState<string | null>(null)
  const [interestsError, setInterestsError] = useState<string | null>(null)
  const [interestsSuccess, setInterestsSuccess] = useState<string | null>(null)

  const birthId = useId()
  const birthErrorId = useId()
  const interestsErrorId = useId()

  const mountedRef = useRef(true)
  const pendingRef = useRef(false)
  const reconcileRef = useRef<AbortController | null>(null)

  useEffect(() => {
    mountedRef.current = true
    return () => {
      mountedRef.current = false
      reconcileRef.current?.abort()
    }
  }, [])

  const savedSelectedIds = selectedIdsOf(profile)
  const birthDirty = birthInput !== (profile.birthDate ?? '')
  const interestsDirty = !sameIds(selectedIds, savedSelectedIds)
  const busy = pending !== null || unverified
  const hasTopics = profile.topics.length > 0
  const maxDate = today()

  async function reconcileAfterFailure(
    kind: 'birth' | 'interests',
    attempt: { birthDate?: string; topicIds?: string[] },
  ) {
    const controller = new AbortController()
    reconcileRef.current?.abort()
    reconcileRef.current = controller
    try {
      const fresh = await getProfile(controller.signal)
      if (!mountedRef.current || controller.signal.aborted) return

      if (
        kind === 'birth' &&
        attempt.birthDate !== undefined &&
        fresh.birthDate === attempt.birthDate
      ) {
        setProfile(fresh)
        setBirthInput(fresh.birthDate ?? '')
        setBirthError(null)
        setBirthSuccess('Дата рождения сохранена.')
        onBirthSaved()
        return
      }

      if (
        kind === 'interests' &&
        attempt.topicIds !== undefined &&
        sameIds(selectedIdsOf(fresh), attempt.topicIds)
      ) {
        setProfile(fresh)
        setSelectedIds(selectedIdsOf(fresh))
        setInterestsError(null)
        setInterestsSuccess('Интересы сохранены.')
        onInterestsSaved()
        return
      }

      setProfile(fresh)
      const known = new Set(fresh.topics.map((topic) => topic.id))
      setSelectedIds((current) => current.filter((id) => known.has(id)))
    } catch (reconcileError) {
      if (reconcileError instanceof ApiError && reconcileError.kind === 'aborted') return
      if (mountedRef.current) setUnverified(true)
    } finally {
      if (reconcileRef.current === controller) reconcileRef.current = null
    }
  }

  function handleBirthChange(value: string) {
    setBirthInput(value)
    setBirthError(null)
    setBirthSuccess(null)
  }

  async function handleBirthSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (pendingRef.current || unverified) return

    const value = birthInput.trim()
    const problem = validateBirthDate(value)
    if (problem) {
      setBirthSuccess(null)
      setBirthError(problem)
      return
    }

    pendingRef.current = true
    onBusy?.(true)
    setPending('birth')
    setBirthError(null)
    setBirthSuccess(null)

    try {
      const updated = await updateBirthDate(value)
      if (!mountedRef.current) return

      setProfile(updated)
      setBirthInput(updated.birthDate ?? '')
      setBirthSuccess('Дата рождения сохранена.')
      onBirthSaved()
    } catch (error) {
      if (!mountedRef.current) return
      if (error instanceof ApiError && error.kind === 'aborted') return

      setBirthSuccess(null)
      setBirthError(errorText(error) || 'Не удалось сохранить дату рождения.')
      if (uncertain(error)) {
        await reconcileAfterFailure('birth', { birthDate: value })
      }
    } finally {
      pendingRef.current = false
      if (mountedRef.current) {
        setPending(null)
        onBusy?.(false)
      }
    }
  }

  function handleTopicToggle(id: string) {
    if (pendingRef.current || unverified) return
    const next = new Set(selectedIds)
    if (next.has(id)) {
      next.delete(id)
    } else {
      if (next.size >= 100) {
        setInterestsSuccess(null)
        setInterestsError('Можно выбрать не больше 100 тем.')
        return
      }
      next.add(id)
    }
    setSelectedIds(
      profile.topics.filter((topic) => next.has(topic.id)).map((topic) => topic.id),
    )
    setInterestsError(null)
    setInterestsSuccess(null)
  }

  async function handleInterestsSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (pendingRef.current || unverified) return

    const problem = validateTopicIds(selectedIds)
    if (problem) {
      setInterestsSuccess(null)
      setInterestsError(problem)
      return
    }

    pendingRef.current = true
    onBusy?.(true)
    setPending('interests')
    setInterestsError(null)
    setInterestsSuccess(null)

    try {
      const updated = await updateInterests(selectedIds)
      if (!mountedRef.current) return

      setProfile(updated)
      setSelectedIds(selectedIdsOf(updated))
      setInterestsSuccess('Интересы сохранены.')
      onInterestsSaved()
    } catch (error) {
      if (!mountedRef.current) return
      if (error instanceof ApiError && error.kind === 'aborted') return

      setInterestsSuccess(null)
      setInterestsError(errorText(error) || 'Не удалось сохранить интересы.')
      if (uncertain(error)) {
        await reconcileAfterFailure('interests', { topicIds: selectedIds })
      }
    } finally {
      pendingRef.current = false
      if (mountedRef.current) {
        setPending(null)
        onBusy?.(false)
      }
    }
  }

  return (
    <div className={styles.profile}>
      {unverified && <p role="alert" className="error">
        Не удалось проверить изменения. Откройте профиль заново перед повторным сохранением.
      </p>}
      <form
        className={styles.section}
        onSubmit={handleBirthSubmit}
        noValidate
        aria-busy={pending === 'birth'}
      >
        <div className={styles.sectionHead}>
          <span className={styles.badge} aria-hidden="true">
            <Calendar size={18} />
          </span>
          <div className={styles.headText}>
            <h3>Возраст и знак зодиака</h3>
            <p className="muted">Используется для персонального гороскопа</p>
          </div>
        </div>

        {profile.birthDate ? (
          <dl className={styles.stats}>
            <div className={styles.stat}>
              <dt className="muted">Возраст</dt>
              <dd>{profile.age === null ? 'Не указан' : yearsText(profile.age)}</dd>
            </div>
            <div className={styles.stat}>
              <dt className="muted">Знак зодиака</dt>
              <dd>
                {profile.zodiacSign === null ? 'Не указан' : zodiacLabels[profile.zodiacSign]}
              </dd>
            </div>
          </dl>
        ) : (
          <p className={styles.hint}>
            Укажите дату рождения, чтобы увидеть возраст и знак зодиака.
          </p>
        )}

        <div className={styles.fieldGroup}>
          <label className={styles.label} htmlFor={birthId}>
            Дата рождения
          </label>
          <div className={styles.dateRow}>
            <input
              id={birthId}
              className={`field ${styles.dateInput}`}
              type="date"
              value={birthInput}
              max={maxDate}
              onChange={(event) => handleBirthChange(event.target.value)}
              disabled={busy}
              aria-invalid={birthError ? true : undefined}
              aria-describedby={birthError ? birthErrorId : undefined}
              autoComplete="bday"
            />
            <button
              type="submit"
              className={`primary ${styles.action}`}
              disabled={busy || !birthDirty}
            >
              {pending === 'birth' ? 'Сохранение...' : 'Сохранить дату'}
            </button>
          </div>
        </div>

        {birthError && (
          <p id={birthErrorId} className={`error ${styles.message}`} role="alert">
            <CircleAlert size={15} aria-hidden="true" />
            {birthError}
          </p>
        )}
        {birthSuccess && (
          <p className={`success ${styles.message}`} role="status">
            <Check size={15} aria-hidden="true" />
            {birthSuccess}
          </p>
        )}
      </form>

      <form
        className={styles.section}
        onSubmit={handleInterestsSubmit}
        noValidate
        aria-busy={pending === 'interests'}
      >
        <div className={styles.sectionHead}>
          <span className={styles.badge} aria-hidden="true">
            <Sparkles size={18} />
          </span>
          <div className={styles.headText}>
            <h3>Интересы</h3>
            <p className="muted">Отметьте темы, которые вам близки. Лента новостей учтет выбор.</p>
          </div>
        </div>

        {hasTopics ? (
          <fieldset
            className={styles.fieldset}
            aria-describedby={interestsError ? interestsErrorId : undefined}
          >
            <legend className={styles.srOnly}>Темы интересов</legend>
            <div className={styles.chips}>
              {profile.topics.map((topic) => {
                const checked = selectedIds.includes(topic.id)
                return (
                  <label
                    key={topic.id}
                    className={styles.chip}
                    data-selected={checked ? 'true' : 'false'}
                    data-disabled={busy ? 'true' : 'false'}
                  >
                    <input
                      type="checkbox"
                      className={styles.checkbox}
                      checked={checked}
                      onChange={() => handleTopicToggle(topic.id)}
                      disabled={busy}
                    />
                    <span className={styles.checkMark} aria-hidden="true">
                      <Check size={13} strokeWidth={3} />
                    </span>
                    <span className={styles.chipText}>{topic.name}</span>
                  </label>
                )
              })}
            </div>
          </fieldset>
        ) : (
          <p className={styles.hint}>Темы интересов пока недоступны.</p>
        )}

        <div className={styles.actions}>
          <p className="muted" aria-live="polite">
            Выбрано: {selectedIds.length}
          </p>
          <button
            type="submit"
            className={`primary ${styles.action}`}
            disabled={busy || !interestsDirty || !hasTopics}
          >
            {pending === 'interests' ? 'Сохранение...' : 'Сохранить интересы'}
          </button>
        </div>

        {interestsError && (
          <p id={interestsErrorId} className={`error ${styles.message}`} role="alert">
            <CircleAlert size={15} aria-hidden="true" />
            {interestsError}
          </p>
        )}
        {interestsSuccess && (
          <p className={`success ${styles.message}`} role="status">
            <Check size={15} aria-hidden="true" />
            {interestsSuccess}
          </p>
        )}
      </form>
    </div>
  )
}
