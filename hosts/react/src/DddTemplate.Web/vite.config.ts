import path from "node:path";
import tailwindcss from "@tailwindcss/vite";
import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";
//#if (IsPwa)
import { VitePWA } from "vite-plugin-pwa";
//#endif

// In production the API (src/DddTemplate.Api) serves the built app from wwwroot. In development Vite serves
// it and proxies /api to the API's "http" launch profile, so the browser only ever talks to one origin.
const apiProxyTarget = process.env.VITE_API_PROXY_TARGET ?? "http://localhost:5200";

export default defineConfig({
  plugins: [
    react(),
    tailwindcss(),
//#if (IsPwa)
    VitePWA({
      registerType: "autoUpdate",
      injectRegister: "auto",
      includeAssets: ["favicon.svg", "apple-touch-icon.png"],
      manifest: {
        id: "/",
        name: "DddTemplate",
        short_name: "DddTemplate",
        lang: "en",
        theme_color: "#ffffff",
        background_color: "#ffffff",
        display: "standalone",
        start_url: "/",
        scope: "/",
        icons: [
          { src: "pwa-192x192.png", sizes: "192x192", type: "image/png", purpose: "any" },
          { src: "pwa-512x512.png", sizes: "512x512", type: "image/png", purpose: "any" },
          // The placeholder artwork sits inside the maskable safe zone, so the same file works when cropped.
          { src: "pwa-512x512.png", sizes: "512x512", type: "image/png", purpose: "maskable" },
        ],
      },
      workbox: {
        // Precache the app shell, icons, and self-hosted fonts so the installed app opens offline.
        globPatterns: ["**/*.{js,css,html,svg,png,woff2}"],
        // Server routes are never the SPA: let them reach the API instead of the cached index.html.
        navigateFallbackDenylist: [/^\/api(\/|$)/, /^\/health(\/|$)/, /^\/openapi(\/|$)/],
      },
    }),
//#endif
  ],
  resolve: {
    alias: {
      "@": path.resolve(import.meta.dirname, "./src"),
    },
  },
  server: {
    port: 5173,
    proxy: {
      "/api": {
        target: apiProxyTarget,
        changeOrigin: true,
      },
    },
  },
});
