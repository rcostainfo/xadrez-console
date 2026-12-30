import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react()],
  // three.js sozinho passa do limite padrão; ele fica num arquivo à parte, baixado só na visão 3D.
  build: { chunkSizeWarningLimit: 1200 },
})
