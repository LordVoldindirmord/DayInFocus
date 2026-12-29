import { array, bool, instant, nullable, num, oneOf, request, shape, str, uuid, type Validated } from '@shared/data'

const reason = shape({
  summary: str, isSelectedTopic: bool, interestBonus: num, feedbackWeight: num, score: num,
})
const article = shape({
  id: uuid, title: str, url: str, sourceId: uuid, sourceName: str, topicId: uuid, topicName: str,
  publishedAt: nullable(instant), isInteresting: nullable(bool), canRate: bool,
  dataMode: oneOf('live', 'cached', 'sample'), reason,
})
const source = shape({
  id: uuid, name: str, topicId: uuid, state: oneOf('available', 'unavailable', 'notFetched'),
  lastSuccessfulFetchAt: nullable(instant), message: nullable(str),
})
const weight = shape({ topicId: uuid, name: str, isSelected: bool, feedbackWeight: num })
const personalization = shape({ topics: array(weight) })
const feed = shape({ items: array(article), sources: array(source), personalization })
const feedback = shape({ articleId: uuid, isInteresting: bool, topic: weight })

export type Feed = Validated<typeof feed>
export type Article = Validated<typeof article>
export const getFeed = (signal: AbortSignal) => request('/api/news?limit=50', { signal, validate: feed })
export const rateArticle = (id: string, isInteresting: boolean) =>
  request('/api/news/' + id + '/feedback', {
    method: 'PUT', json: { isInteresting },
    validate: (v): v is Validated<typeof feedback> => feedback(v) && v.articleId === id,
  })
export const resetFeed = () =>
  request('/api/news/personalization/reset', { method: 'POST', validate: personalization })

export function articleLink(url: string) {
  try {
    const target = new URL(url)
    if (['https:', 'http:'].includes(target.protocol)) return target.href
  } catch { /* Заголовок останется доступен без ссылки. */ }
}
