import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    // Any request that starts with /api is passed on to our ASP.NET backend
    proxy: {
      '/api': 'http://localhost:5140',
    },
  },
})
