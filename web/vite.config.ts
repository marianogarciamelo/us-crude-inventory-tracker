import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  test: {
    environment: 'jsdom',
    setupFiles: ['./src/test/setup.ts'],
    // Pin the clock's zone so date formatting tests behave the same on every machine.
    env: { TZ: 'America/New_York' },
  },
})
