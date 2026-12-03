import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

function parseConnectOrigins(...values: Array<string | undefined>): string[] {
  const origins = new Set<string>();
  for (const value of values) {
    if (!value) continue;
    for (const part of value.split(/[,\s]+/)) {
      const raw = part.trim();
      if (!raw) continue;
      if (raw === 'self') {
        origins.add("'self'");
        continue;
      }
      try {
        const url = new URL(raw);
        origins.add(url.origin);
        if (url.protocol === 'https:') origins.add(`wss://${url.host}`);
        if (url.protocol === 'http:') origins.add(`ws://${url.host}`);
      } catch {
        // Ignore malformed env values in dev/test environments.
      }
    }
  }
  return [...origins];
}

const connectOrigins = parseConnectOrigins(
  process.env.VITE_CSP_CONNECT_SRC,
  process.env.VITE_API_BASE_URL,
  process.env.VITE_SIGNALR_HUB_URL
);

const cspConnectSrc = (connectOrigins.length > 0 ? connectOrigins : ["'self'"]).join(' ');
const cspPlugin = {
  name: 'clinicbook-csp-connect-src',
  transformIndexHtml: (html: string) => html.replaceAll('__CSP_CONNECT_ORIGINS__', cspConnectSrc)
};

export default defineConfig({
  base: process.env.VITE_BASE_PATH ?? '/',
  plugins: [react(), cspPlugin],
  server: {
    port: 5173,
    strictPort: true,
    proxy: {
      '/api': {
        target: 'http://localhost:8080',
        changeOrigin: false,
        secure: false
      }
    }
  },
  preview: {
    port: 5173,
    strictPort: true
  },
  build: {
    target: 'es2022',
    sourcemap: true,
    rollupOptions: {
      onwarn(warning, defaultHandler) {
        // SignalR ships misplaced PURE annotations; Rollup removes them safely.
        if (warning.code === 'INVALID_ANNOTATION' && warning.id?.includes('@microsoft/signalr')) {
          return;
        }
        defaultHandler(warning);
      }
    }
  }
});
