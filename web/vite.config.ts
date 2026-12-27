import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

// Geliştirmede /api istekleri yerel API'ye yönlenir (README, "Yerel çalıştırma"). API HTTPS'tedir: oturum ve
// CSRF çerezleri yalnız HTTPS'e yazılır (docs/security.md); yerel geliştirme sertifikası kendinden imzalıdır.
export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      "/api": { target: "https://localhost:5081", secure: false },
    },
  },
});
