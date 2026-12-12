import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import axe from "axe-core";
import { describe, expect, it } from "vitest";
import { FIXED_NOW, health } from "../test/health";
import { setViewportNarrow } from "../test/setup";
import { at, auth } from "../test/auth";
import { App, Root } from "./App";

/** jsdom düzen ve renk hesaplamaz: kontrast (color-contrast) burada ölçülemez; mockup ve S-1…S-5 ekran görüntüleriyle doğrulanır. */
async function violations(container: HTMLElement) {
  const result = await axe.run(container, { rules: { "color-contrast": { enabled: false } } });
  return result.violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(" ")).join(", ")}`);
}

describe("Accessibility", () => {
  it("healthy shell has no axe violations and page language is tr", async () => {
    health.ok();
    const { container } = render(<App now={FIXED_NOW} />);
    await screen.findByText("Veritabanı ✓ çalışıyor");

    expect(await violations(container)).toEqual([]);
    expect(readFileSync(resolve(__dirname, "../../index.html"), "utf8")).toContain('<html lang="tr">');
  });

  it("error state has no axe violations; alert and live status roles exist", async () => {
    health.dbDown();
    const { container } = render(<App now={FIXED_NOW} />);
    await screen.findByRole("alert");

    expect(screen.getByRole("status")).toHaveAttribute("aria-live", "polite");
    expect(await violations(container)).toEqual([]);
  });

  it("narrow shell with open menu has no axe violations", async () => {
    setViewportNarrow(true);
    health.ok();
    const user = userEvent.setup();
    const { container } = render(<App now={FIXED_NOW} />);
    await user.click(screen.getByRole("button", { name: "Menüyü aç" }));

    expect(await violations(container)).toEqual([]);
  });

  it("keyboard path: Tab reaches Karne, skips disabled items, reaches retry", async () => {
    health.apiDown();
    const user = userEvent.setup();
    render(<App now={FIXED_NOW} />);
    await screen.findByRole("alert");

    await user.tab();
    expect(screen.getByRole("link", { name: "Karne" })).toHaveFocus();
    await user.tab();
    expect(screen.getByRole("button", { name: "Tekrar dene" })).toHaveFocus();
  });

  it("keyboard path on narrow viewport: menu button opens menu with Enter", async () => {
    setViewportNarrow(true);
    health.ok();
    const user = userEvent.setup();
    render(<App now={FIXED_NOW} />);

    await user.tab();
    expect(screen.getByRole("button", { name: "Menüyü aç" })).toHaveFocus();
    await user.keyboard("{Enter}");
    expect(screen.getByRole("navigation", { name: "Ana menü" })).toBeInTheDocument();
  });

  it("auth screens have no axe violations", async () => {
    const user = userEvent.setup();
    auth.signedOut("session_expired");
    auth.loginProblem(401, "invalid_credentials");
    at("/giris?expired=1");
    const login = render(<Root now={FIXED_NOW} />);
    await screen.findByRole("status");
    expect(await violations(login.container)).toEqual([]);
    await user.type(screen.getByLabelText("E-posta"), "ayse@atlas.com");
    await user.type(screen.getByLabelText("Parola"), "yanlis-parola-123");
    await user.click(screen.getByRole("button", { name: "Giriş yap" }));
    await screen.findByRole("alert");
    expect(await violations(login.container)).toEqual([]);
    login.unmount();

    auth.registerProblem(409, "registration_failed");
    at("/kayit");
    const register = render(<Root now={FIXED_NOW} />);
    await screen.findByRole("heading", { name: "Kurumunuzu kaydedin" });
    await user.click(screen.getByRole("button", { name: "Kaydol ve karneye geç" }));
    expect(await violations(register.container)).toEqual([]);
    register.unmount();

    health.ok();
    auth.signedIn();
    at("/");
    const shell = render(<Root now={FIXED_NOW} />);
    await user.click(await screen.findByRole("button", { name: "Ayşe Yılmaz (Sahip)" }));
    expect(await violations(shell.container)).toEqual([]);
    at("/");
  });

  it("register form keyboard path: Tab through fields, Enter submits", async () => {
    auth.signedOut();
    auth.registerOk();
    health.ok();
    at("/kayit");
    const user = userEvent.setup();
    render(<Root now={FIXED_NOW} />);
    await screen.findByRole("heading", { name: "Kurumunuzu kaydedin" });

    await user.tab();
    expect(screen.getByLabelText("Kurum adı")).toHaveFocus();
    await user.keyboard("Atlas Mühendislik");
    await user.tab();
    expect(screen.getByLabelText("Adınız ve soyadınız")).toHaveFocus();
    await user.keyboard("Ayşe Yılmaz");
    await user.tab();
    expect(screen.getByLabelText("E-posta")).toHaveFocus();
    await user.keyboard("ayse@atlas.com");
    await user.tab();
    expect(screen.getByLabelText("Parola")).toHaveFocus();
    expect(screen.getByLabelText("Parola")).toHaveAttribute("autocomplete", "new-password");
    await user.keyboard("uzun-bir-parola-123{Enter}");

    expect(await screen.findByRole("button", { name: "Ayşe Yılmaz (Sahip)" })).toBeInTheDocument();
    at("/");
  });
});
