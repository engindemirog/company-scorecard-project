import type { ReactNode } from "react";
import { texts } from "../../shared/ui/texts";

/** Giriş ekranları: navigasyonsuz düz zemin, ortada kart (design system, AppShell README; mockup S-1, S-5). */
export function AuthLayout({ title, intro, children }: { title: string; intro?: string; children: ReactNode }) {
  return (
    <main className="auth-page">
      <div className="auth-column">
        <p className="auth-brand">
          {texts.brand.first} <span className="auth-brand-accent">{texts.brand.second}</span>
        </p>
        <section className="auth-card" aria-labelledby="auth-title">
          <h1 id="auth-title" className="auth-title">
            {title}
          </h1>
          {intro && <p className="auth-intro">{intro}</p>}
          {children}
        </section>
      </div>
    </main>
  );
}
