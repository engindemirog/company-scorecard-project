import { texts } from "../shared/ui/texts";
import type { SystemStatus } from "./use-system-status";

/** Üst çubuktaki sistem durumu; değişimi canlı bölge olarak duyurulur. */
export function SystemStatusIndicator({ status }: { status: SystemStatus }) {
  return (
    <div role="status" aria-live="polite" className="status">
      <span className="status-label">{texts.status.label}</span>{" "}
      {status === "loading" ? (
        <span>{texts.status.checking}</span>
      ) : (
        <>
          <span className={`dot ${status === "api-down" ? "dot-down" : "dot-up"}`} aria-hidden="true" />
          <span>{status === "api-down" ? texts.status.apiDown : texts.status.apiUp}</span>{" "}
          <span
            className={`dot ${status === "ok" ? "dot-up" : status === "db-down" ? "dot-down" : "dot-unknown"}`}
            aria-hidden="true"
          />
          <span>
            {status === "ok" ? texts.status.dbUp : status === "db-down" ? texts.status.dbDown : texts.status.dbUnknown}
          </span>
        </>
      )}
    </div>
  );
}

/** API ya da veritabanına ulaşılamadığında uyarı ve "Tekrar dene". */
export function SystemAlert({ status, onRetry }: { status: SystemStatus; onRetry: () => void }) {
  if (status !== "api-down" && status !== "db-down") return null;
  const api = status === "api-down";
  return (
    <div role="alert" className="alert">
      <div>
        <strong>{api ? texts.alert.apiTitle : texts.alert.dbTitle}</strong>{" "}
        {api ? texts.alert.apiBody : texts.alert.dbBody}
      </div>
      <button type="button" className="alert-retry" onClick={onRetry}>
        {texts.alert.retry}
      </button>
    </div>
  );
}
