import { defineConfig, mergeConfig } from 'vitest/config'
import viteConfig from './vite.config.ts'

/**
 * Наследует настройки Vite для тестов, принудительно отключая чтение сертификата через mode=test.
 * @param env Окружение конфигурации, переданное Vitest.
 * @returns Конфигурация tests/unit с алиасами проекта и средой node по умолчанию.
 */
export default defineConfig((env) => mergeConfig(viteConfig({ ...env, mode: 'test' }), {
  test: {
    include: ['tests/unit/**/*.test.{ts,tsx}'],
    environment: 'node',
  },
}))
