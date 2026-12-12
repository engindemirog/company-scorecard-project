import { defineConfig } from "vitest/config";
import react from "@vitejs/plugin-react";

// Determinizm (docs/testing.md): sabit saat dilimi ve locale; watch yok (check `--run` verir).
process.env.TZ = "Europe/Istanbul";

export default defineConfig({
  plugins: [react()],
  test: {
    environment: "jsdom",
    globals: true,
    setupFiles: ["./src/test/setup.ts"],
    include: ["src/**/*.test.{ts,tsx}"],
    pool: "threads",
    restoreMocks: true,
  },
});
