import path from 'node:path'
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: {
      '@': path.resolve(import.meta.dirname, './src'),
    },
  },
  server: {
    // API Quarkusa (quarkus dev na :8080) pod tym samym adresem co front - bez CORS
    proxy: {
      '/api': 'http://localhost:8080',
    },
  },
})
