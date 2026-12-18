import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// The dev server forwards /api to the ASP.NET Core API on port 5080.
export default defineConfig({
  plugins: [react()],
  server: { port: 5173, proxy: { '/api': 'http://localhost:5080' } },
})
