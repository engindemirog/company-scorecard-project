import { delay, http, HttpResponse } from "msw";
import type { CurrentUser } from "../shared/api/client";
import { server } from "./server";

/** Kimlik uç noktalarının yanıtları (API sözleşmesi: tests/CompanyScorecard.Api.IntegrationTests). */
export const owner: CurrentUser = {
  userId: "0193b3a0-0000-7000-8000-000000000001",
  organizationId: "0193b3a0-0000-7000-8000-0000000000aa",
  organizationName: "Atlas Mühendislik",
  fullName: "Ayşe Yılmaz",
  role: "owner",
  email: "ayse@atlasmuhendislik.com.tr",
};

const problem = (status: number, code: string, extra: Record<string, unknown> = {}) =>
  HttpResponse.json(
    { status, code, title: code, traceId: "00-test", ...extra },
    { status, headers: { "Content-Type": "application/problem+json" } },
  );

/** Son giden POST gövdeleri ve CSRF başlıkları — testler isteği doğrular. */
export const sent: { path: string; body: unknown; csrf: string | null }[] = [];

const record = async (path: string, request: Request) => {
  const text = await request.text();
  sent.push({ path, body: text ? JSON.parse(text) : null, csrf: request.headers.get("X-CSRF-TOKEN") });
};

export const auth = {
  /** Varsayılan: CSRF belirteci verilir, oturum yoktur. */
  signedOut: (code: "unauthenticated" | "session_expired" = "unauthenticated") =>
    server.use(
      http.get("/api/auth/csrf", () => HttpResponse.json({ token: "csrf-1" })),
      http.get("/api/auth/me", () => problem(401, code)),
    ),
  signedIn: (user: CurrentUser = owner) =>
    server.use(
      http.get("/api/auth/csrf", () => HttpResponse.json({ token: "csrf-1" })),
      http.get("/api/auth/me", () => HttpResponse.json(user)),
    ),
  meUnreachable: () =>
    server.use(
      http.get("/api/auth/csrf", () => HttpResponse.json({ token: "csrf-1" })),
      http.get("/api/auth/me", () => HttpResponse.error()),
    ),
  loginOk: (redirectTo = "/") =>
    server.use(
      http.post("/api/auth/login", async ({ request }) => {
        await record("login", request);
        return HttpResponse.json({ user: owner, redirectTo });
      }),
    ),
  loginProblem: (status: number, code: string) =>
    server.use(
      http.post("/api/auth/login", async ({ request }) => {
        await record("login", request);
        return problem(status, code);
      }),
    ),
  loginNetworkError: () => server.use(http.post("/api/auth/login", () => HttpResponse.error())),
  loginNever: () =>
    server.use(
      http.post("/api/auth/login", async ({ request }) => {
        await record("login", request);
        await delay("infinite");
        return HttpResponse.json({});
      }),
    ),
  registerOk: () =>
    server.use(
      http.post("/api/auth/register", async ({ request }) => {
        await record("register", request);
        return HttpResponse.json({ user: owner, redirectTo: "/" });
      }),
    ),
  registerProblem: (status: number, code: string, errors?: Record<string, string>) =>
    server.use(
      http.post("/api/auth/register", async ({ request }) => {
        await record("register", request);
        return problem(status, code, errors ? { errors } : {});
      }),
    ),
  registerGatewayError: () =>
    server.use(http.post("/api/auth/register", () => new HttpResponse("<html>", { status: 502 }))),
  csrfSlow: (ms: number) =>
    server.use(
      http.get("/api/auth/csrf", async () => {
        await delay(ms);
        return HttpResponse.json({ token: "csrf-slow" });
      }),
    ),
  registerNever: () =>
    server.use(
      http.post("/api/auth/register", async () => {
        await delay("infinite");
        return HttpResponse.json({});
      }),
    ),
  logoutOk: () =>
    server.use(
      http.post("/api/auth/logout", async ({ request }) => {
        await record("logout", request);
        return new HttpResponse(null, { status: 204 });
      }),
    ),
  logoutFails: () => server.use(http.post("/api/auth/logout", () => HttpResponse.error())),
};

/** Testin başında tarayıcı adresi. */
export function at(path: string) {
  window.history.replaceState(null, "", path);
}
