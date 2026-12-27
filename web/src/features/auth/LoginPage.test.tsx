import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { Root } from "../../app/App";
import { at, auth, sent } from "../../test/auth";
import { FIXED_NOW, health } from "../../test/health";

async function openLogin(path = "/giris") {
  at(path);
  const user = userEvent.setup();
  render(<Root now={FIXED_NOW} />);
  await screen.findByRole("heading", { name: "Giriş yapın" });
  return user;
}

async function fill(user: ReturnType<typeof userEvent.setup>, email: string, password: string) {
  await user.type(screen.getByLabelText("E-posta"), email);
  await user.type(screen.getByLabelText("Parola"), password);
}

describe("LoginPage (spec 0002, S-5…S-9)", () => {
  beforeEach(() => {
    sent.length = 0;
    health.ok();
    auth.signedOut();
  });
  afterEach(() => at("/"));

  it("signs in with CSRF header and lands on karne", async () => {
    auth.loginOk();
    const user = await openLogin();
    await fill(user, "ayse@atlasmuhendislik.com.tr", "uzun-bir-parola-123");
    await user.click(screen.getByRole("button", { name: "Giriş yap" }));

    expect(await screen.findByRole("button", { name: /Ayşe Yılmaz \(Sahip\)/ })).toBeInTheDocument();
    expect(window.location.pathname).toBe("/");
    expect(sent[0]).toMatchObject({
      path: "login",
      csrf: "csrf-1",
      body: { email: "ayse@atlasmuhendislik.com.tr", returnUrl: null },
    });
  });

  it("wrong credentials clear password", async () => {
    auth.loginProblem(401, "invalid_credentials");
    const user = await openLogin();
    await fill(user, "ayse@atlasmuhendislik.com.tr", "yanlis-parola-123");
    await user.click(screen.getByRole("button", { name: "Giriş yap" }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "E-posta veya parola hatalı. Bilgilerinizi kontrol edip yeniden deneyin.",
    );
    expect(screen.getByLabelText("Parola")).toHaveValue("");
    expect(screen.getByLabelText("E-posta")).toHaveValue("ayse@atlasmuhendislik.com.tr");
  });

  it("locked and rate-limited responses show their messages", async () => {
    auth.loginProblem(429, "login_locked");
    const user = await openLogin();
    await fill(user, "ayse@atlasmuhendislik.com.tr", "dogru-parola-12345");
    await user.click(screen.getByRole("button", { name: "Giriş yap" }));
    expect(await screen.findByRole("alert")).toHaveTextContent("Çok fazla deneme. 15 dakika sonra tekrar deneyin.");

    auth.loginProblem(429, "rate_limited");
    await user.type(screen.getByLabelText("Parola"), "dogru-parola-12345");
    await user.click(screen.getByRole("button", { name: "Giriş yap" }));
    await waitFor(() =>
      expect(screen.getByRole("alert")).toHaveTextContent("Çok fazla istek. Biraz sonra tekrar deneyin."),
    );
  });

  it("submitting disables button", async () => {
    auth.loginNever();
    const user = await openLogin();
    await fill(user, "ayse@atlasmuhendislik.com.tr", "uzun-bir-parola-123");
    await user.click(screen.getByRole("button", { name: "Giriş yap" }));

    const button = await screen.findByRole("button", { name: "Giriş yapılıyor…" });
    expect(button).toBeDisabled();
    expect(screen.getByLabelText("E-posta")).toHaveAttribute("readonly");
    await user.keyboard("{Enter}");
    expect(sent.filter((s) => s.path === "login")).toHaveLength(1);
  });

  it("network error keeps email", async () => {
    auth.loginNetworkError();
    const user = await openLogin();
    await fill(user, "ayse@atlasmuhendislik.com.tr", "uzun-bir-parola-123");
    await user.click(screen.getByRole("button", { name: "Giriş yap" }));

    expect(await screen.findByRole("alert")).toHaveTextContent("Sunucuya ulaşılamıyor.");
    expect(screen.getByLabelText("E-posta")).toHaveValue("ayse@atlasmuhendislik.com.tr");
    expect(screen.getByLabelText("Parola")).toHaveValue("");
    expect(screen.getByRole("button", { name: "Giriş yap" })).toBeEnabled();
  });

  it("empty fields show required errors and focus the first", async () => {
    const user = await openLogin();
    await user.click(screen.getByRole("button", { name: "Giriş yap" }));

    expect(screen.getByLabelText("E-posta")).toHaveFocus();
    expect(screen.getByLabelText("E-posta")).toHaveAttribute("aria-invalid", "true");
    expect(screen.getByLabelText("E-posta")).toHaveAccessibleDescription("Bu alan zorunlu.");
    expect(sent).toHaveLength(0);
  });

  it("expired notice is a status message", async () => {
    await openLogin("/giris?expired=1&returnUrl=%2Fkarne");

    expect(screen.getByRole("status")).toHaveTextContent(
      "Oturumunuz sona erdi. Yeniden giriş yapınca kaldığınız sayfaya dönersiniz.",
    );
  });
});
