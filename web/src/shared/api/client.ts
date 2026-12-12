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
