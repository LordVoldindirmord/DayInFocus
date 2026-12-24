import { fileURLToPath, URL } from 'node:url'
import { existsSync, readFileSync } from 'node:fs'
import react, { reactCompilerPreset } from '@vitejs/plugin-react'
import babel from '@rolldown/plugin-babel'
import { defineConfig, type ServerOptions } from 'vite'

/** Слои, для которых одинаково настраиваются алиасы Vite и TypeScript. */
const layers = ['app', 'pages', 'widgets', 'features', 'entities', 'shared']

/**
 * Читает существующий локальный сертификат и ключ для dev/preview; не создает сертификаты и не меняет доверие.
 * @returns Объект с содержимым cert и key в Buffer для HTTPS-сервера Vite.
 * @throws {Error} Сертификат или ключ отсутствует; перед запуском требуется npm run https:setup.
 * @throws {NodeJS.ErrnoException} Файлы нельзя прочитать, например из-за отсутствия доступа или удаления между проверкой и чтением.
 */
function readLocalHttps() {
  const cert = new URL('./.certs/localhost.pem', import.meta.url)
  const key = new URL('./.certs/localhost.key', import.meta.url)

  if (!existsSync(cert) || !existsSync(key)) {
    throw new Error('Local HTTPS certificate is missing. Run npm run https:setup first.')
  }

  return { cert: readFileSync(cert), key: readFileSync(key) }
}

export default defineConfig(({ command, mode }) => {
  const localServer: ServerOptions = {
    host: 'localhost',
    port: 3001,
    strictPort: true,
    https: command === 'serve' && mode !== 'test' ? readLocalHttps() : undefined,
  }

  return {
    server: {
      ...localServer,
      fs: {
        deny: ['.env', '.env.*', '*.{crt,pem,key,p12,pfx,cer,der}', '.npmrc', '.yarnrc.yml', '**/.git/**', '**/.certs/**'],
      },
    },
    preview: localServer,
    plugins: [
      react(),
      babel({ presets: [reactCompilerPreset()] }),
    ],
    resolve: {
      alias: Object.fromEntries(
        layers.map((layer) => [
          `@${layer}`,
          fileURLToPath(new URL(`./src/${layer}`, import.meta.url)),
        ]),
      ),
    },
  }
})
