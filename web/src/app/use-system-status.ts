import { useCallback, useEffect, useRef, useState } from "react";
import { getHealth } from "../shared/api/client";

export type SystemStatus = "loading" | "ok" | "api-down" | "db-down";

/** Yanıt gelmeyen kontrol bu süreden sonra "ulaşılamıyor" sayılır (spec 0001, Gereksinim 4). */
export const STATUS_TIMEOUT_MS = 5000;

/** Sistem durumu yalnız açılışta ve "Tekrar dene" ile kontrol edilir; periyodik kontrol yoktur. */
export function useSystemStatus(): { status: SystemStatus; retry: () => void } {
  const [status, setStatus] = useState<SystemStatus>("loading");
  const [attempt, setAttempt] = useState(0);
  const current = useRef(0);

  useEffect(() => {
    const id = ++current.current;
    const controller = new AbortController();
    const timer = setTimeout(() => controller.abort(), STATUS_TIMEOUT_MS);
    getHealth(controller.signal)
      .then((report) => {
        if (id === current.current) setStatus(report.database === "up" ? "ok" : "db-down");
      })
      .catch(() => {
        if (id === current.current) setStatus("api-down");
      })
      .finally(() => clearTimeout(timer));
    return () => {
      clearTimeout(timer);
      controller.abort();
    };
  }, [attempt]);

  const retry = useCallback(() => {
    setStatus("loading");
    setAttempt((n) => n + 1);
  }, []);

  return { status, retry };
}
