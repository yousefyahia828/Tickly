import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// Backend as reachable from this machine (Docker maps the api container to 5000).
const target = 'http://localhost:5000';

export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      '/api': { target, changeOrigin: true },
      // SignalR hubs live at the root of the API, outside /api. ws: true enables WebSockets.
      '/hubs': { target, changeOrigin: true, ws: true },
    },
  },
});
