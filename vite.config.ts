import { defineConfig } from "vite";
import { VitePWA } from "vite-plugin-pwa";
import { readFileSync, existsSync } from "node:fs";

const buildNumber = existsSync("./VERSION")
  ? readFileSync("./VERSION", "utf-8").trim() || "dev"
  : "dev";

export default defineConfig({
  server: { host: true, port: 5173 },
  build: {
    rollupOptions: {
      input: {
        main: "index.html",
        proto3d: "proto3d.html",
      },
    },
  },
  define: {
    __APP_VERSION__: JSON.stringify(buildNumber),
  },
  plugins: [
    VitePWA({
      registerType: "autoUpdate",
      includeAssets: [
        "favicon.ico",
        "apple-touch-icon-180x180.png",
        "icon.png",
      ],
      manifest: {
        name: "Stämme: Jäger und Sammler",
        short_name: "Stämme: Jäger und Sammler",
        description: "Stämme: Jäger und Sammler — multiplayer survival.",
        lang: "de",
        start_url: "/",
        scope: "/",
        display: "standalone",
        orientation: "any",
        background_color: "#0d1a0d",
        theme_color: "#1a3a1a",
        icons: [
          {
            src: "pwa-64x64.png",
            sizes: "64x64",
            type: "image/png",
          },
          {
            src: "pwa-192x192.png",
            sizes: "192x192",
            type: "image/png",
          },
          {
            src: "pwa-512x512.png",
            sizes: "512x512",
            type: "image/png",
          },
          {
            src: "maskable-icon-512x512.png",
            sizes: "512x512",
            type: "image/png",
            purpose: "maskable",
          },
        ],
      },
      workbox: {
        globPatterns: ["**/*.{js,css,html,svg,png,ico,webmanifest}"],
        globIgnores: ["**/image/*.png", "wiki/**"],
        navigateFallbackDenylist: [/^\/ws/, /^\/api/, /^\/wiki/],
      },
    }),
  ],
});
