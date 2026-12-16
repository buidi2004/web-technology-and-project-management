import { fileURLToPath, URL } from 'node:url'
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url)),
    },
  },
  build: {
    rolldownOptions: {
      output: {
        codeSplitting: {
          groups: [
            {
              debugName: 'vendor-chunks',
              name(moduleId) {
                if (
                  moduleId.includes('node_modules/react/') ||
                  moduleId.includes('node_modules/react-dom/') ||
                  moduleId.includes('node_modules/react-router')
                ) {
                  return 'vendor-react';
                }
                if (
                  moduleId.includes('node_modules/lucide-react/') ||
                  moduleId.includes('node_modules/radix-ui/') ||
                  moduleId.includes('node_modules/class-variance-authority/') ||
                  moduleId.includes('node_modules/clsx/') ||
                  moduleId.includes('node_modules/tailwind-merge/')
                ) {
                  return 'vendor-ui';
                }
                if (moduleId.includes('node_modules/qrcode.react/')) {
                  return 'vendor-qr';
                }
                return null;
              },
            },
          ],
        },
      },
    },
  },
})
