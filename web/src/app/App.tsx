import { useEffect } from "react";
import { LoginPage } from "../features/auth/LoginPage";
import { RegisterPage } from "../features/auth/RegisterPage";
import { KarnePage } from "../features/karne/KarnePage";
import { logout, type CurrentUser } from "../shared/api/client";
import { calendarQuarter, calendarQuarterLabel } from "../shared/time/quarter";
import { AppShell } from "./AppShell";
import { HOME_PATH, LOGIN_PATH, REGISTER_PATH, loginHref, navigate, safeReturnUrl, useRoute } from "./router";
import { useSession } from "./session";
import { useSystemStatus } from "./use-system-status";

interface AppProps {
  now?: () => Date;
  user?: CurrentUser;
  onLogout?: () => Promise<void>;
}

/** Oturum açık kabuk ve karne (spec 0001); kullanıcı menüsü spec 0002, S-10. */
export function App({ now = () => new Date(), user, onLogout }: AppProps) {
  const { status, retry } = useSystemStatus();
  const today = now();
  return (
    <AppShell quarter={calendarQuarterLabel(today)} status={status} onRetry={retry} user={user} onLogout={onLogout}>
      <KarnePage loading={status === "loading"} quarter={calendarQuarter(today).quarter} />
    </AppShell>
  );
}

/**
 * Uygulamanın kökü: rota + oturum. Girişsiz kullanıcı giriş sayfasına, oturumu açık kullanıcı
 * giriş/kayıt sayfasından karneye gider (spec 0002, Gereksinim 6, 8).
 */
export function Root({ now }: { now?: () => Date }) {
  const route = useRoute();
  const session = useSession();
  const { state, signIn, signOut } = session;

  useEffect(() => {
    if (state.status === "signed-in" && route.name !== "app") navigate(HOME_PATH, { replace: true });
    if (state.status === "signed-out" && route.name === "app")
      navigate(loginHref(route.path, state.expired), { replace: true });
  }, [state, route]);

  if (state.status === "loading") return null;

  if (state.status === "unreachable" && route.name === "app") {
    return <App now={now} />;
  }

  if (state.status === "signed-in" && route.name === "app") {
    const handleLogout = async () => {
      await logout();
      signOut();
      navigate(LOGIN_PATH, { replace: true });
    };
    return <App now={now} user={state.user} onLogout={handleLogout} />;
  }

  const onSignedIn = (user: CurrentUser, redirectTo: string) => {
    signIn(user);
    navigate(safeReturnUrl(redirectTo), { replace: true });
  };

  if (route.name === "register") {
    return <RegisterPage onSignedIn={onSignedIn} loginHref={LOGIN_PATH} onNavigate={(href) => navigate(href)} />;
  }

  if (route.name === "login") {
    return (
      <LoginPage
        returnUrl={route.returnUrl}
        expired={route.expired}
        onSignedIn={onSignedIn}
        registerHref={REGISTER_PATH}
        onNavigate={(href) => navigate(href)}
      />
    );
  }

  return null;
}
