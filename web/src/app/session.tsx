import { useCallback, useEffect, useState } from "react";
import { ApiProblemError, getCurrentUser, type CurrentUser } from "../shared/api/client";

export type SessionState =
  | { status: "loading" }
  | { status: "signed-out"; expired: boolean }
  | { status: "unreachable" }
  | { status: "signed-in"; user: CurrentUser };

/** Açılışta oturumu sunucuya sorar; sunucu tek doğruluk kaynağıdır (çerez HttpOnly, okunamaz). */
export function useSession() {
  const [state, setState] = useState<SessionState>({ status: "loading" });
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let active = true;
    getCurrentUser()
      .then((user) => {
        if (active) setState({ status: "signed-in", user });
      })
      .catch((error: unknown) => {
        if (!active) return;
        if (error instanceof ApiProblemError && error.status === 401) {
          setState({ status: "signed-out", expired: error.code === "session_expired" });
        } else {
          setState({ status: "unreachable" });
        }
      });
    return () => {
      active = false;
    };
  }, [attempt]);

  const signIn = useCallback((user: CurrentUser) => setState({ status: "signed-in", user }), []);
  const signOut = useCallback(() => setState({ status: "signed-out", expired: false }), []);
  const retry = useCallback(() => {
    setState({ status: "loading" });
    setAttempt((n) => n + 1);
  }, []);

  return { state, signIn, signOut, retry };
}
