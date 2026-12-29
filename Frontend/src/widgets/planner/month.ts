export function monthOf(date: string, delta = 0) {
  const start = new Date(date)
  start.setUTCDate(1)
  start.setUTCMonth(start.getUTCMonth() + delta)
  const end = new Date(start)
  end.setUTCMonth(end.getUTCMonth() + 1, 0)
  const from = start.toISOString().slice(0, 10)
  const to = end.toISOString().slice(0, 10)
  const days = Array.from({ length: end.getUTCDate() }, (_, i) =>
    from.slice(0, 8) + String(i + 1).padStart(2, '0'))
  const name = start.toLocaleDateString('ru', { month: 'long', timeZone: 'UTC' })
  return {
    from, to, days, offset: (start.getUTCDay() + 6) % 7,
    label: name.charAt(0).toUpperCase() + name.slice(1) + ' ' + start.getUTCFullYear(),
  }
}
