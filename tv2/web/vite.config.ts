import { defineConfig } from 'vitest/config';
import {loadEnv} from 'vite';
import react from '@vitejs/plugin-react';
import tailwindcss from '@tailwindcss/vite';
export default defineConfig(({command,mode})=>{
 if(command==='build'&&loadEnv(mode,process.cwd(),'VITE_').VITE_ENABLE_DEV_AUTH==='true')throw new Error('Release build refuses VITE_ENABLE_DEV_AUTH=true. Integrate with M1.');
 return {plugins:[react(),tailwindcss()],server:{port:5173,strictPort:true,proxy:{'/api':{target:'http://127.0.0.1:5082',changeOrigin:true}}},test:{environment:'jsdom',setupFiles:['./src/test-setup.ts'],include:['src/**/*.test.{ts,tsx}']}};
});
