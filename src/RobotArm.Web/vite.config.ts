import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'

export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    port: 5173,
    strictPort: true, // CORS yalnız 5173'e izin verir; başka porta kaymak yerine hata versin
    proxy: {
      '/api': 'http://localhost:5063',
      '/hubs': { target: 'http://localhost:5063', ws: true },
    },
  },
})
