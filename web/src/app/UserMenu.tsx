import { useEffect, useId, useRef, useState } from "react";
import type { CurrentUser } from "../shared/api/client";
import { texts } from "../shared/ui/texts";

interface UserMenuProps {
  user: CurrentUser;
  onLogout: () => Promise<void>;
}

/** Üst çubuktaki kullanıcı çipi ve menüsü — mockup S-10 (spec 0002, Gereksinim 11). */
export function UserMenu({ user, onLogout }: UserMenuProps) {
  const [open, setOpen] = useState(false);
  const [busy, setBusy] = useState(false);
  const [failed, setFailed] = useState(false);
  const menuId = useId();
  const container = useRef<HTMLDivElement>(null);
  const chip = useRef<HTMLButtonElement>(null);
  const role = texts.user.roles[user.role];

  useEffect(() => {
    if (!open) return;
    const onKey = (event: KeyboardEvent) => {
      if (event.key === "Escape") {
        setOpen(false);
        chip.current?.focus();
      }
    };
    const onPointer = (event: PointerEvent) => {
      if (!container.current?.contains(event.target as Node)) setOpen(false);
    };
    document.addEventListener("keydown", onKey);
    document.addEventListener("pointerdown", onPointer);
    return () => {
      document.removeEventListener("keydown", onKey);
      document.removeEventListener("pointerdown", onPointer);
    };
  }, [open]);

  const handleLogout = async () => {
    setBusy(true);
    setFailed(false);
    try {
      await onLogout();
    } catch {
      setFailed(true);
      setBusy(false);
    }
  };

  return (
    <div className="user-menu" ref={container}>
      <button
        ref={chip}
        type="button"
        className="user-chip"
        aria-expanded={open}
        aria-controls={menuId}
        onClick={() => setOpen((value) => !value)}
      >
        <span className="user-avatar" aria-hidden="true">
          {initials(user.fullName)}
        </span>
        {texts.user.chip(user.fullName, role)}
      </button>
      {open && (
        <div id={menuId} className="user-panel" role="group" aria-label={texts.user.menuLabel}>
          <p className="user-panel-name">{user.fullName}</p>
          <p className="user-panel-line">{user.email}</p>
          <p className="user-panel-line">{texts.user.organizationLine(user.organizationName, role)}</p>
          {failed && (
            <p className="user-panel-error" role="alert">
              {texts.user.logoutFailed}
            </p>
          )}
          <button type="button" className="button button-secondary" disabled={busy} onClick={handleLogout}>
            {busy ? texts.user.loggingOut : texts.user.logout}
          </button>
        </div>
      )}
    </div>
  );
}

function initials(fullName: string): string {
  return fullName
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toLocaleUpperCase("tr-TR"))
    .join("");
}
