import { tanstackRouter } from '@tanstack/router-plugin/vite';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

// The .NET host is the only origin the browser sees. In development it forwards every request that
// matches no backend endpoint to this dev server, WebSocket included. So there is no proxy here,
// and no `hmr` setting: the HMR client connects back to the origin that served the page.
export default defineConfig({
  base: '/',
  plugins: [
    // The router plugin must come before the React plugin.
    tanstackRouter({ target: 'react', autoCodeSplitting: true }),
    react(),
  ],
  server: {
    // Aspire sets PORT. A taken port is an error, never a silent move to the next one.
    port: Number(process.env.PORT) || 5173,
    strictPort: true,
    allowedHosts: ['.dev.localhost', 'localhost'],
  },
});
