/** Читает публичный адрес API при первом обращении транспорта и при следующих запросах. */
export function getApiBaseUrl(): string {
  const value = import.meta.env.VITE_API_BASE_URL?.trim()
  if (!value) {
    throw new Error('Укажите VITE_API_BASE_URL в .env.local перед обращением к API')
  }

  let url: URL
  try {
    url = new URL(value)
  } catch {
    throw new Error('VITE_API_BASE_URL должен содержать абсолютный HTTPS-адрес API')
  }

  if (url.protocol !== 'https:' || url.username || url.password || url.href !== `${url.origin}/`) {
    throw new Error('VITE_API_BASE_URL должен содержать HTTPS-адрес API без пути, параметров и учетных данных')
  }

  return url.origin
}
