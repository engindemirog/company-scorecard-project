import { useId, useState, type ReactNode } from "react";
import { texts } from "../shared/ui/texts";
import { NARROW_QUERY, useMediaQuery } from "./use-media-query";
import type { SystemStatus } from "./use-system-status";
import { SystemAlert, SystemStatusIndicator } from "./SystemStatus";
import type { CurrentUser } from "../shared/api/client";
import { UserMenu } from "./UserMenu";

interface AppShellProps {
  quarter: string;
  status: SystemStatus;
  onRetry: () => void;
  user?: CurrentUser;
  onLogout?: () => Promise<void>;
  children: ReactNode;
}

/** Karne kabuğu — mockup sürümü 1797065141-b212, S-1…S-5 (spec 0001); kullanıcı menüsü spec 0002, S-10. */
export function AppShell({ quarter, status, onRetry, user, onLogout, children }: AppShellProps) {
  const narrow = useMediaQuery(NARROW_QUERY);
  const [menuOpen, setMenuOpen] = useState(false);
  const navId = useId();
  const showNav = !narrow || menuOpen;

  return (
    <div className="shell">
      {showNav && (
        <nav id={navId} className="shell-nav" aria-label={texts.nav.label}>
          <div className="brand">
            {texts.brand.first} <span className="brand-accent">{texts.brand.second}</span>
          </div>
          <ul>
            <li>
              <a href="/" aria-current="page" className="nav-item nav-item-active">
                {texts.nav.karne}
              </a>
            </li>
            {texts.nav.disabled.map((label) => (
              <li key={label}>
                <a role="link" aria-disabled="true" className="nav-item nav-item-disabled">
                  {label} <span className="soon">{texts.nav.soon}</span>
                </a>
              </li>
            ))}
          </ul>
          <div className="nav-footer">{texts.nav.footer}</div>
        </nav>
      )}
      <div className="shell-content">
        <header className="topbar">
          <div className="topbar-title">
            {narrow && (
              <button
                type="button"
                className="menu-button"
                aria-expanded={menuOpen}
                aria-controls={navId}
                aria-label={menuOpen ? texts.nav.close : texts.nav.open}
                onClick={() => setMenuOpen((open) => !open)}
              >
                <svg
                  width="18"
                  height="18"
                  viewBox="0 0 24 24"
                  fill="none"
                  stroke="currentColor"
                  strokeWidth="2"
                  aria-hidden="true"
                >
                  <path d="M3 6h18M3 12h18M3 18h18" />
                </svg>
              </button>
            )}
            <span>{texts.header.title(quarter)}</span>
          </div>
          <div className="topbar-end">
            <SystemStatusIndicator status={status} />
            {user && onLogout && <UserMenu user={user} onLogout={onLogout} />}
          </div>
        </header>
        <main className="page">
          <SystemAlert status={status} onRetry={onRetry} />
          {children}
        </main>
      </div>
    </div>
  );
}
