import { defineConfig, mergeConfig } from 'vite'
import base from '../vite.config.ts'

const api = process.env.TV4_E2E ? 'http://127.0.0.1:5085' : 'http://127.0.0.1:5084'

export default mergeConfig(base, defineConfig({
  server: {
    host: '127.0.0.1', port: 5184, strictPort: true,
    proxy: { '/api': api, '/dev/session': api },
  },
}))
