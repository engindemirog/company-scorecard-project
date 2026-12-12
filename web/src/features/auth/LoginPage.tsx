import { useRef, useState, type FormEvent, type MouseEvent } from "react";
import { ApiProblemError, login, type CurrentUser } from "../../shared/api/client";
import { texts } from "../../shared/ui/texts";
import { AuthLayout } from "./AuthLayout";
import { FormField } from "./FormField";

type Notice = "wrong" | "locked" | "rate" | "offline" | null;

interface LoginPageProps {
  returnUrl: string | null;
  expired: boolean;
  onSignedIn: (user: CurrentUser, redirectTo: string) => void;
  registerHref: string;
  onNavigate: (href: string) => void;
}

/** Giriş — mockup S-5…S-9 (spec 0002, Gereksinim 6–8). */
export function LoginPage({ returnUrl, expired, onSignedIn, registerHref, onNavigate }: LoginPageProps) {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [errors, setErrors] = useState<{ email?: string; password?: string }>({});
  const [notice, setNotice] = useState<Notice>(null);
  const [submitting, setSubmitting] = useState(false);
  const inFlight = useRef(false);
  const emailInput = useRef<HTMLInputElement>(null);
  const passwordInput = useRef<HTMLInputElement>(null);

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (inFlight.current) return;
    const next = {
      email: email.trim() ? undefined : texts.auth.required,
      password: password.trim() ? undefined : texts.auth.required,
    };
    setErrors(next);
    if (next.email) return emailInput.current?.focus();
    if (next.password) return passwordInput.current?.focus();

    inFlight.current = true;
    setSubmitting(true);
    setNotice(null);
    try {
      const result = await login(email, password, returnUrl);
      onSignedIn(result.user, result.redirectTo);
      return;
    } catch (error) {
      setNotice(noticeFor(error));
      setPassword("");
    }
    inFlight.current = false;
    setSubmitting(false);
  };

  const goRegister = (event: MouseEvent<HTMLAnchorElement>) => {
    event.preventDefault();
    onNavigate(registerHref);
  };

  return (
    <AuthLayout title={texts.auth.login.title}>
      {notice ? (
        <div className="notice notice-error" role="alert">
          {noticeText(notice)}
        </div>
      ) : (
        expired && (
          <div className="notice notice-info" role="status">
            {texts.auth.login.expired}
          </div>
        )
      )}
      <form className="auth-form" noValidate onSubmit={submit}>
        <FormField
          ref={emailInput}
          label={texts.auth.email}
          type="email"
          name="email"
          autoComplete="username"
          value={email}
          readOnly={submitting}
          error={errors.email}
          onChange={(e) => setEmail(e.target.value)}
        />
        <FormField
          ref={passwordInput}
          label={texts.auth.password}
          type="password"
          name="password"
          autoComplete="current-password"
          value={password}
          readOnly={submitting}
          error={errors.password}
          onChange={(e) => setPassword(e.target.value)}
        />
        <button type="submit" className="button button-primary button-block" disabled={submitting}>
          {submitting ? texts.auth.login.submitting : texts.auth.login.submit}
        </button>
      </form>
      <p className="auth-switch">
        {texts.auth.login.switchText}{" "}
        <a href={registerHref} onClick={goRegister}>
          {texts.auth.login.switchLink}
        </a>
      </p>
    </AuthLayout>
  );
}

function noticeFor(error: unknown): Notice {
  if (!(error instanceof ApiProblemError)) return "offline";
  if (error.code === "invalid_credentials") return "wrong";
  if (error.code === "login_locked") return "locked";
  if (error.code === "rate_limited") return "rate";
  return "offline";
}

function noticeText(notice: Exclude<Notice, null>): string {
  switch (notice) {
    case "wrong":
      return texts.auth.login.wrong;
    case "locked":
      return texts.auth.login.locked;
    case "rate":
      return texts.auth.rateLimited;
    case "offline":
      return texts.auth.offline;
  }
}
