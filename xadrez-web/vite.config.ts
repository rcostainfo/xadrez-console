import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

const servidor = process.env.XADREZ_SERVIDOR ?? 'http://localhost:5080'

export default defineConfig({
  plugins: [react()],
  // O navegador só fala com este endereço; API e tempo real são repassados ao Xadrez.Servidor.
  server: {
    proxy: {
      '/api': servidor,
      '/hub': { target: servidor, ws: true },
    },
  },
  // three.js sozinho passa do limite padrão; ele fica num arquivo à parte, baixado só na visão 3D.
  build: { chunkSizeWarningLimit: 1200 },
})
