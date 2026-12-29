// Локальный приемник для единственного формата писем DayInFocus в Development.
// Не пересылает почту. Понимает только STARTTLS, AUTH PLAIN и одиночную HTML-часть.
import { randomBytes } from 'node:crypto'
import { readFileSync } from 'node:fs'
import { createServer } from 'node:https'
import { createServer as smtp } from 'node:net'
import { createSecureContext, TLSSocket } from 'node:tls'

const certs = {
  key: readFileSync(new URL('../.certs/localhost.key', import.meta.url)),
  cert: readFileSync(new URL('../.certs/localhost.pem', import.meta.url)),
}
const context = createSecureContext(certs)
const mailbox = '/inbox/' + randomBytes(18).toString('hex')
const recipient = 'day-' + randomBytes(4).toString('hex') + '@example.test'
let latest

function receive(message) {
  const pos = message.indexOf('\r\n\r\n')
  const body = message.slice(pos + 4)
  const html = /encoding:\s*base64/i.test(message.slice(0, pos))
    ? Buffer.from(body, 'base64').toString()
    : body.replace(/=\r\n/g, '').replace(/=([0-9a-f]{2})/ig, (_, hex) => String.fromCharCode(parseInt(hex, 16)))
  const match = html.match(/https:\/\/localhost:3001\/(confirm-email|reset-password)\?[^"'\s<>]+/)
  if (!match) return false
  const url = new URL(match[0].replaceAll('&amp;', '&'))
  const userId = url.searchParams.get('userId')
  const token = url.searchParams.get('token')
  if (!userId || !token) return false
  url.search = new URLSearchParams({ userId, token }).toString()
  latest = { url, expires: Date.now() + 600_000 }
  console.log('Получено письмо. Обновите страницу локального ящика.')
  return true
}

function accept(socket, secure = false) {
  let buffer = ''
  let data
  let accepted = false
  let authorized = false
  socket.on('error', () => socket.destroy())
  socket.setTimeout(30000, () => socket.destroy())
  const reply = text => socket.write(text + '\r\n')
  if (!secure) reply('220 localhost')
  socket.on('data', function read(chunk) {
    buffer += chunk.toString()
    if (buffer.length + (data?.length ?? 0) > 65536) return socket.destroy()
    while (buffer.includes('\r\n')) {
      const index = buffer.indexOf('\r\n')
      const line = buffer.slice(0, index)
      buffer = buffer.slice(index + 2)
      if (data !== undefined) {
        if (line !== '.') { data += line + '\r\n'; continue }
        reply(receive(data) ? '250 OK' : '550 Invalid test message')
        data = undefined
        accepted = false
      } else if (line === 'QUIT') {
        return socket.end('221 Bye\r\n')
      } else if (line.startsWith('EHLO ')) {
        reply('250-localhost\r\n250 ' + (secure ? 'AUTH PLAIN' : 'STARTTLS'))
      } else if (line === 'STARTTLS' && !secure) {
        socket.off('data', read)
        reply('220 Ready')
        return accept(new TLSSocket(socket, { isServer: true, secureContext: context }), true)
      } else if (!secure) {
        reply('530 STARTTLS required')
      } else if (line.startsWith('AUTH PLAIN ')) {
        // Только фиктивные данные локального теста, не учетные данные приложения.
        authorized = Buffer.from(line.slice(11), 'base64').toString().startsWith('\0calendar@example.test\0')
        reply(authorized ? '235 2.7.0 OK' : '535 Test credentials required')
      } else if (!authorized) {
        reply('530 AUTH required')
      } else if (line.startsWith('RCPT TO:')) {
        accepted = line.toLowerCase() === 'rcpt to:<' + recipient + '>'
        reply(accepted ? '250 OK' : '550 Unknown test address')
      } else if (line === 'DATA' && accepted) {
        data = ''
        reply('354 Go')
      } else if (line.startsWith('MAIL FROM:') || line === 'RSET') {
        accepted = false
        reply('250 OK')
      } else reply('502 Unsupported')
    }
  })
}

function inbox(req, res) {
  res.setHeader('Cache-Control', 'no-store')
  res.setHeader('Referrer-Policy', 'no-referrer')
  res.setHeader('Content-Security-Policy', "default-src 'none'; frame-ancestors 'none'; base-uri 'none'")
  if (req.headers.host !== 'localhost:25292' || req.method !== 'GET' || req.url !== mailbox) {
    res.writeHead(404).end()
    return
  }
  const action = latest?.url.pathname === '/confirm-email' ? 'Подтвердить почту' : 'Сменить пароль'
  const link = latest && latest.expires > Date.now()
    ? '<a href="' + latest.url.href.replaceAll('&', '&amp;') + '">' + action + '</a>'
    : 'Свежих писем нет. После отправки обновите страницу.'
  res.setHeader('Content-Type', 'text/html;charset=utf-8')
  res.end('<!doctype html><html lang="ru"><title>Тестовая почта</title><h1>Почта DayInFocus</h1><p>' +
    recipient + '</p><p>' + link + '</p></html>')
}

for (const host of ['127.0.0.1', '::1']) {
  smtp(socket => accept(socket)).listen(25291, host)
  createServer(certs, inbox).listen(25292, host)
}
console.log('Локальный ящик для проверки. Не публикуйте этот адрес.')
console.log('https://localhost:25292' + mailbox)
console.log('Зарегистрируйтесь с адресом ' + recipient)
