/** Tipli API istemcisi — önyüzün API'ye tek erişim noktası (F-6). */

export type ComponentStatus = "up" | "down";

export interface HealthReport {
  api: ComponentStatus;
  database: ComponentStatus;
}

export class ApiUnreachableError extends Error {
  constructor(message = "api unreachable") {
    super(message);
    this.name = "ApiUnreachableError";
  }
}

/** /api/health: 200 (veritabanı çalışıyor) ya da 503 (veritabanı düşük) yanıtı rapor taşır; diğer her şey "API'ye ulaşılamıyor"dur. */
export async function getHealth(signal?: AbortSignal): Promise<HealthReport> {
  let response: Response;
  try {
    response = await fetch("/api/health", { signal, headers: { Accept: "application/json" } });
  } catch {
    throw new ApiUnreachableError();
  }
  if (response.status !== 200 && response.status !== 503) {
    throw new ApiUnreachableError(`unexpected status ${response.status}`);
  }
  try {
    const body = (await response.json()) as Partial<HealthReport>;
    if (body.api !== "up" || (body.database !== "up" && body.database !== "down")) {
      throw new ApiUnreachableError("unexpected body");
    }
    return { api: body.api, database: body.database };
  } catch {
    throw new ApiUnreachableError("unexpected body");
  }
}

/**
 * Kayıt, giriş ve çıkışın toplam süresi: CSRF belirtecinin alınması ve olası tek yeniden deneme dahil
 * tüm işlem bu süreyi aşarsa "Sunucuya ulaşılamıyor" (spec 0002, AC-13; review round 1, L-2).
 */
export const REQUEST_TIMEOUT_MS = 5000;

export type Role = "owner";

/** Oturumdaki kullanıcı (API: GET /api/auth/me). */
export interface CurrentUser {
  userId: string;
  organizationId: string;
  organizationName: string;
  fullName: string;
  role: Role;
  email: string;
}

export interface SignedIn {
  user: CurrentUser;
  redirectTo: string;
}

export type RegisterField = "organizationName" | "fullName" | "email" | "password";

/** API'nin ProblemDetails yanıtı: sabit `code` ve (doğrulamada) alan → hata kodu. */
export class ApiProblemError extends Error {
  readonly status: number;
  readonly code: string;
  readonly errors: Partial<Record<RegisterField, string>>;

  constructor(status: number, code: string, errors: Partial<Record<RegisterField, string>> = {}) {
    super(code);
    this.name = "ApiProblemError";
    this.status = status;
    this.code = code;
    this.errors = errors;
  }
}

let csrfToken: Promise<string> | null = null;

/** CSRF belirteci oturuma bağlıdır: giriş, kayıt ve çıkıştan sonra yenisi alınır. Testler de temiz başlamak için çağırır. */
export function resetCsrfToken() {
  csrfToken = null;
}

function fetchCsrfToken(signal: AbortSignal): Promise<string> {
  csrfToken ??= request("/api/auth/csrf", { method: "GET" }, signal).then(async (response) => {
    const body = (await readJson(response)) as { token?: unknown } | null;
    if (!response.ok || typeof body?.token !== "string") throw new ApiUnreachableError("csrf");
    return body.token;
  });
  csrfToken.catch(() => resetCsrfToken());
  return csrfToken;
}

/** İşlemin tamamına tek bir son tarih koyar; süre dolunca işlemin bütün istekleri iptal olur. */
async function withDeadline<T>(operation: (signal: AbortSignal) => Promise<T>): Promise<T> {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), REQUEST_TIMEOUT_MS);
  try {
    return await operation(controller.signal);
  } catch (error) {
    throw controller.signal.aborted ? new ApiUnreachableError("timeout") : error;
  } finally {
    clearTimeout(timer);
  }
}

/** Ağ hatası ve iptal "ulaşılamıyor"dur. Son tarih verilmezse istek kendi süresiyle sınırlanır. */
async function request(path: string, init: RequestInit, signal?: AbortSignal): Promise<Response> {
  if (!signal) return withDeadline((own) => request(path, init, own));
  try {
    return await fetch(path, {
      ...init,
      credentials: "same-origin",
      signal,
      headers: { Accept: "application/json", ...init.headers },
    });
  } catch {
    throw new ApiUnreachableError();
  }
}

async function readJson(response: Response): Promise<unknown> {
  try {
    return await response.json();
  } catch {
    return null;
  }
}

/** Sabit kodlu ProblemDetails → ApiProblemError; başka her yanıt (502, HTML, boş gövde) → ulaşılamıyor. */
async function problemFrom(response: Response): Promise<ApiProblemError | ApiUnreachableError> {
  const body = (await readJson(response)) as { code?: unknown; errors?: unknown } | null;
  if (typeof body?.code !== "string") return new ApiUnreachableError(`unexpected status ${response.status}`);
  const errors =
    typeof body.errors === "object" && body.errors !== null ? (body.errors as ApiProblemError["errors"]) : {};
  return new ApiProblemError(response.status, body.code, errors);
}

function isCurrentUser(value: unknown): value is CurrentUser {
  const u = value as Partial<CurrentUser> | null;
  return (
    typeof u?.userId === "string" &&
    typeof u.organizationName === "string" &&
    typeof u.fullName === "string" &&
    u.role === "owner" &&
    typeof u.email === "string"
  );
}

/** CSRF korumalı POST; belirteç bayatsa (csrf_invalid) bir kez yenisiyle dener. */
async function post(path: string, signal: AbortSignal, body?: unknown, retried = false): Promise<Response> {
  const token = await fetchCsrfToken(signal);
  const response = await request(
    path,
    {
      method: "POST",
      headers: { "Content-Type": "application/json", "X-CSRF-TOKEN": token },
      body: body === undefined ? undefined : JSON.stringify(body),
    },
    signal,
  );
  if (response.status === 400 && !retried) {
    const problem = await problemFrom(response.clone());
    if (problem instanceof ApiProblemError && problem.code === "csrf_invalid") {
      resetCsrfToken();
      return post(path, signal, body, true);
    }
  }
  return response;
}

async function signedIn(response: Response): Promise<SignedIn> {
  if (!response.ok) throw await problemFrom(response);
  const body = (await readJson(response)) as Partial<SignedIn> | null;
  if (!isCurrentUser(body?.user) || typeof body.redirectTo !== "string")
    throw new ApiUnreachableError("unexpected body");
  resetCsrfToken();
  return { user: body.user, redirectTo: body.redirectTo };
}

/** Oturumdaki kullanıcı; oturum yoksa 401 → ApiProblemError (unauthenticated | session_expired). */
export async function getCurrentUser(): Promise<CurrentUser> {
  const response = await request("/api/auth/me", { method: "GET" });
  if (!response.ok) throw await problemFrom(response);
  const body = await readJson(response);
  if (!isCurrentUser(body)) throw new ApiUnreachableError("unexpected body");
  return body;
}

export async function register(input: Record<RegisterField, string>): Promise<SignedIn> {
  return withDeadline(async (signal) => signedIn(await post("/api/auth/register", signal, input)));
}

export async function login(email: string, password: string, returnUrl: string | null): Promise<SignedIn> {
  return withDeadline(async (signal) =>
    signedIn(await post("/api/auth/login", signal, { email, password, returnUrl })),
  );
}

export async function logout(): Promise<void> {
  await withDeadline(async (signal) => {
    const response = await post("/api/auth/logout", signal);
    if (!response.ok && response.status !== 401) throw await problemFrom(response);
  });
  resetCsrfToken();
}
