import { useRef, useState, type FormEvent, type MouseEvent } from "react";
import { ApiProblemError, register, type CurrentUser, type RegisterField } from "../../shared/api/client";
import { texts } from "../../shared/ui/texts";
import { AuthLayout } from "./AuthLayout";
import { FormField } from "./FormField";

type Values = Record<RegisterField, string>;
type Errors = Partial<Record<RegisterField, string>>;
type Notice = "in-use" | "rate" | "offline" | null;

const FIELDS: RegisterField[] = ["organizationName", "fullName", "email", "password"];
const NAME_MAX = 100;
const EMAIL_MAX = 254;
const PASSWORD_MIN = 12;
const PASSWORD_MAX = 128;

interface RegisterPageProps {
  onSignedIn: (user: CurrentUser, redirectTo: string) => void;
  loginHref: string;
  onNavigate: (href: string) => void;
}

/** Kurum kaydı — mockup S-1…S-4, S-9 (spec 0002, Gereksinim 1–5). */
export function RegisterPage({ onSignedIn, loginHref, onNavigate }: RegisterPageProps) {
  const [values, setValues] = useState<Values>({ organizationName: "", fullName: "", email: "", password: "" });
  const [errors, setErrors] = useState<Errors>({});
  const [notice, setNotice] = useState<Notice>(null);
  const [submitting, setSubmitting] = useState(false);
  const inFlight = useRef(false);
  const organizationNameInput = useRef<HTMLInputElement>(null);
  const fullNameInput = useRef<HTMLInputElement>(null);
  const emailInput = useRef<HTMLInputElement>(null);
  const passwordInput = useRef<HTMLInputElement>(null);
  const inputs = {
    organizationName: organizationNameInput,
    fullName: fullNameInput,
    email: emailInput,
    password: passwordInput,
  };

  const focusFirstError = (found: Errors) => {
    const first = FIELDS.find((field) => found[field]);
    if (first) inputs[first].current?.focus();
  };

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    if (inFlight.current) return;
    const found = validate(values);
    setErrors(found);
    if (Object.keys(found).length > 0) return focusFirstError(found);

    inFlight.current = true;
    setSubmitting(true);
    setNotice(null);
    try {
      const result = await register(values);
      onSignedIn(result.user, result.redirectTo);
      return;
    } catch (error) {
      if (error instanceof ApiProblemError && error.code === "validation_failed") {
        const fromServer = serverErrors(error.errors);
        setErrors(fromServer);
        focusFirstError(fromServer);
      } else {
        setNotice(noticeFor(error));
      }
      setValues((current) => ({ ...current, password: "" }));
    }
    inFlight.current = false;
    setSubmitting(false);
  };

  const goLogin = (event: MouseEvent<HTMLAnchorElement>) => {
    event.preventDefault();
    onNavigate(loginHref);
  };

  const field = (name: RegisterField) => ({
    name,
    value: values[name],
    readOnly: submitting,
    error: errors[name],
    onChange: (e: { target: { value: string } }) => setValues((current) => ({ ...current, [name]: e.target.value })),
  });

  return (
    <AuthLayout title={texts.auth.register.title} intro={texts.auth.register.intro}>
      {notice && (
        <div className="notice notice-error" role="alert">
          {notice === "in-use" ? (
            <>
              {texts.auth.register.inUse}{" "}
              <a href={loginHref} onClick={goLogin}>
                {texts.auth.register.inUseLink}
              </a>
              .
            </>
          ) : notice === "rate" ? (
            texts.auth.rateLimited
          ) : (
            texts.auth.offline
          )}
        </div>
      )}
      <form className="auth-form" noValidate onSubmit={submit}>
        <FormField
          label={texts.auth.register.organizationName}
          autoComplete="organization"
          ref={organizationNameInput}
          {...field("organizationName")}
        />
        <FormField
          label={texts.auth.register.fullName}
          autoComplete="name"
          ref={fullNameInput}
          {...field("fullName")}
        />
        <FormField label={texts.auth.email} type="email" autoComplete="username" ref={emailInput} {...field("email")} />
        <FormField
          label={texts.auth.password}
          type="password"
          autoComplete="new-password"
          help={texts.auth.register.passwordHelp}
          ref={passwordInput}
          {...field("password")}
        />
        <p className="auth-note">{texts.auth.register.defaults}</p>
        <button type="submit" className="button button-primary button-block" disabled={submitting}>
          {submitting ? texts.auth.register.submitting : texts.auth.register.submit}
        </button>
      </form>
      <p className="auth-switch">
        {texts.auth.register.switchText}{" "}
        <a href={loginHref} onClick={goLogin}>
          {texts.auth.register.switchLink}
        </a>
      </p>
    </AuthLayout>
  );
}

/** İstemci tarafı kurallar sunucudakiyle aynı; sızdırılmış parola yalnız sunucuda denetlenir. */
function validate(values: Values): Errors {
  const errors: Errors = {};
  const name = (field: "organizationName" | "fullName") => {
    const value = values[field].trim();
    if (!value) errors[field] = texts.auth.required;
    else if (value.length > NAME_MAX) errors[field] = texts.auth.nameTooLong;
  };
  name("organizationName");
  name("fullName");
  const email = values.email.trim();
  if (!email) errors.email = texts.auth.required;
  else if (email.length > EMAIL_MAX) errors.email = texts.auth.emailTooLong;
  else if (!/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(email)) errors.email = texts.auth.emailFormat;
  const password = values.password.trim();
  if (!password) errors.password = texts.auth.required;
  else if (password.length < PASSWORD_MIN) errors.password = texts.auth.passwordTooShort;
  else if (password.length > PASSWORD_MAX) errors.password = texts.auth.passwordTooLong;
  return errors;
}

function serverErrors(codes: Partial<Record<RegisterField, string>>): Errors {
  const errors: Errors = {};
  for (const field of FIELDS) {
    const code = codes[field];
    if (!code) continue;
    errors[field] =
      code === "required"
        ? texts.auth.required
        : code === "invalid_format"
          ? texts.auth.emailFormat
          : code === "too_short"
            ? texts.auth.passwordTooShort
            : code === "breached"
              ? texts.auth.passwordBreached
              : field === "email"
                ? texts.auth.emailTooLong
                : field === "password"
                  ? texts.auth.passwordTooLong
                  : texts.auth.nameTooLong;
  }
  return errors;
}

function noticeFor(error: unknown): Notice {
  if (error instanceof ApiProblemError && error.code === "registration_failed") return "in-use";
  if (error instanceof ApiProblemError && error.code === "rate_limited") return "rate";
  return "offline";
}
