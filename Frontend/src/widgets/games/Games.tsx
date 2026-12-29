import { DiceTile, TarotTile } from '@features/entertainment'
import styles from './Games.module.scss'

export function Games({ date }: { date: string }) {
  return (
    <div className={styles.games}>
      <TarotTile key={date} date={date} />
      <DiceTile />
    </div>
  )
}
