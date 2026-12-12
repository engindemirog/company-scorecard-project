import { http, HttpResponse, delay } from "msw";
import { server } from "./server";

/** Sağlık uç noktası yanıtları (API sözleşmesi: tests/.../HealthEndpointTests.cs). */
export const health = {
  ok: () => server.use(http.get("/api/health", () => HttpResponse.json({ api: "up", database: "up" }))),
  dbDown: () =>
    server.use(http.get("/api/health", () => HttpResponse.json({ api: "up", database: "down" }, { status: 503 }))),
  apiDown: () => server.use(http.get("/api/health", () => HttpResponse.error())),
  gatewayError: () => server.use(http.get("/api/health", () => new HttpResponse(null, { status: 502 }))),
  never: () =>
    server.use(
      http.get("/api/health", async () => {
        await delay("infinite");
        return HttpResponse.json({});
      }),
    ),
};

/** 12 Aralık 2026, 12:00 İstanbul. */
export const FIXED_NOW = () => new Date("2026-12-12T09:00:00Z");
