// @ts-check
import { defineConfig } from 'astro/config';

import tailwindcss from '@tailwindcss/vite';

// https://astro.build/config
export default defineConfig({
  vite: {
    plugins: [tailwindcss()],
    server: {
      // En desarrollo, /api va a la API de .NET (puerto de launchSettings.json).
      proxy: {
        '/api': 'http://localhost:5119'
      }
    }
  }
});
