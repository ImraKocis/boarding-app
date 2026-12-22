/// <reference types="vitest/config" />
import vue from '@vitejs/plugin-vue'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [vue()],
  // The API allows this origin only (SupportPage:Origins), so the port must not drift.
  server: { port: 5173, strictPort: true },
  test: { environment: 'jsdom' },
})
