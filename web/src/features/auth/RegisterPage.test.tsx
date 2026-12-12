import { act, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { Root } from "../../app/App";
import { REQUEST_TIMEOUT_MS, resetCsrfToken } from "../../shared/api/client";
import { at, auth, sent } from "../../test/auth";
import { FIXED_NOW, health } from "../../test/health";

type User = ReturnType<typeof userEvent.setup>;

async function openRegister(user: User = userEvent.setup()) {
  at("/kayit");
  render(<Root now={FIXED_NOW} />);
  await screen.findByRole("heading", { name: "Kurumunuzu kaydedin" });
  return user;
}

async function fillValid(user: User) {
  await user.type(screen.getByLabelText("Kurum adı"), "Atlas Mühendislik");
  await user.type(screen.getByLabelText("Adınız ve soyadınız"), "Ayşe Yılmaz");
  await user.type(screen.getByLabelText("E-posta"), "ayse@atlasmuhendislik.com.tr");
  await user.type(screen.getByLabelText("Parola"), "uzun-bir-parola-123");
}

describe("RegisterPage (spec 0002, S-1…S-4, S-9)", () => {
  beforeEach(() => {
    sent.length = 0;
    health.ok();
    auth.signedOut();
  });
  afterEach(() => {
    vi.useRealTimers();
    at("/");
  });

  it("registers and lands on karne", async () => {
    auth.registerOk();
    const user = await openRegister();
    expect(
      screen.getByText("Para birimi Türk lirası, mali yıl Ocak, saat dilimi İstanbul olarak ayarlanır."),
    ).toBeInTheDocument();
    await fillValid(user);
    await user.click(screen.getByRole("button", { name: "Kaydol ve karneye geç" }));

    expect(await screen.findByRole("button", { name: "Ayşe Yılmaz (Sahip)" })).toBeInTheDocument();
    expect(window.location.pathname).toBe("/");
    expect(sent[0]).toMatchObject({
      path: "register",
      csrf: "csrf-1",
      body: { organizationName: "Atlas Mühendislik", fullName: "Ayşe Yılmaz", email: "ayse@atlasmuhendislik.com.tr" },
    });
  });

  it("shows field errors and focuses first invalid", async () => {
    const user = await openRegister();
    await user.type(screen.getByLabelText("Adınız ve soyadınız"), "   ");
    await user.type(screen.getByLabelText("E-posta"), "ayse@atlas");
    await user.type(screen.getByLabelText("Parola"), "a".repeat(11));
    await user.click(screen.getByRole("button", { name: "Kaydol ve karneye geç" }));

    expect(screen.getByLabelText("Kurum adı")).toHaveFocus();
    expect(screen.getByLabelText("Kurum adı")).toHaveAccessibleDescription("Bu alan zorunlu.");
    expect(screen.getByLabelText("Adınız ve soyadınız")).toHaveAccessibleDescription("Bu alan zorunlu.");
    expect(screen.getByLabelText("E-posta")).toHaveAccessibleDescription("E-posta ad@alanadi.com biçiminde olmalı.");
    expect(screen.getByLabelText("Parola")).toHaveAccessibleDescription(
      "Parola en az 12 karakter olmalı. En az 12 karakter. Sızdırılmış parola listelerinde geçen parolalar kabul edilmez.",
    );
    for (const label of ["Kurum adı", "Adınız ve soyadınız", "E-posta", "Parola"]) {
      expect(screen.getByLabelText(label)).toHaveAttribute("aria-invalid", "true");
    }
    expect(sent).toHaveLength(0);
  });

  it("length limits: 100 and 128 accepted client-side, 101 and 129 rejected", async () => {
    const user = await openRegister();
    await user.click(screen.getByLabelText("Kurum adı"));
    await user.paste("k".repeat(101));
    await user.click(screen.getByLabelText("Adınız ve soyadınız"));
    await user.paste("a".repeat(100));
    await user.click(screen.getByLabelText("E-posta"));
    await user.paste("ayse@atlas.com");
    await user.click(screen.getByLabelText("Parola"));
    await user.paste("p".repeat(129));
    await user.click(screen.getByRole("button", { name: "Kaydol ve karneye geç" }));

    expect(screen.getByLabelText("Kurum adı")).toHaveAccessibleDescription("En fazla 100 karakter olabilir.");
    expect(screen.getByLabelText("Adınız ve soyadınız")).not.toHaveAttribute("aria-invalid");
    expect(screen.getByLabelText("Parola")).toHaveAccessibleDescription(/^Parola en fazla 128 karakter olabilir\./);
  });

  it("server-side breached password is shown under the field", async () => {
    auth.registerProblem(400, "validation_failed", { password: "breached" });
    const user = await openRegister();
    await fillValid(user);
    await user.click(screen.getByRole("button", { name: "Kaydol ve karneye geç" }));

    await waitFor(() => expect(screen.getByLabelText("Parola")).toHaveFocus());
    expect(screen.getByLabelText("Parola")).toHaveAccessibleDescription(
      /^Bu parola sızdırılmış parola listelerinde geçiyor\./,
    );
  });

  it("existing e-mail shows the generic notice with a login link (S-3)", async () => {
    auth.registerProblem(409, "registration_failed");
    const user = await openRegister();
    await fillValid(user);
    await user.click(screen.getByRole("button", { name: "Kaydol ve karneye geç" }));

    const alert = await screen.findByRole("alert");
    expect(alert).toHaveTextContent("Kayıt tamamlanamadı. Bu e-postayla bir hesabınız varsa giriş yapın.");
    await user.click(screen.getByRole("link", { name: "giriş yapın" }));
    expect(await screen.findByRole("heading", { name: "Giriş yapın" })).toBeInTheDocument();
  });

  it("unexpected gateway response counts as unreachable (S-9)", async () => {
    auth.registerGatewayError();
    const user = await openRegister();
    await fillValid(user);
    await user.click(screen.getByRole("button", { name: "Kaydol ve karneye geç" }));

    expect(await screen.findByRole("alert")).toHaveTextContent("Sunucuya ulaşılamıyor.");
  });

  it("timeout keeps fields except password", async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true });
    auth.registerNever();
    const user = await openRegister(userEvent.setup({ advanceTimers: vi.advanceTimersByTime }));
    await fillValid(user);
    await user.click(screen.getByRole("button", { name: "Kaydol ve karneye geç" }));
    expect(screen.getByRole("button", { name: "Kaydediliyor…" })).toBeDisabled();

    await act(() => vi.advanceTimersByTimeAsync(REQUEST_TIMEOUT_MS));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Sunucuya ulaşılamıyor. Bağlantınızı kontrol edip yeniden deneyin. Girdiğiniz bilgiler silinmedi.",
    );
    expect(screen.getByLabelText("Kurum adı")).toHaveValue("Atlas Mühendislik");
    expect(screen.getByLabelText("Adınız ve soyadınız")).toHaveValue("Ayşe Yılmaz");
    expect(screen.getByLabelText("E-posta")).toHaveValue("ayse@atlasmuhendislik.com.tr");
    expect(screen.getByLabelText("Parola")).toHaveValue("");
  });

  it("one 5 s deadline covers the CSRF token fetch and the request", async () => {
    // Belirteç 4 sn'de gelir, kayıt hiç yanıt vermez: uyarı 9. değil 5. saniyede çıkar (review round 1, L-2).
    vi.useFakeTimers({ shouldAdvanceTime: true });
    resetCsrfToken();
    const user = await openRegister(userEvent.setup({ advanceTimers: vi.advanceTimersByTime }));
    auth.csrfSlow(4000);
    auth.registerNever();
    await fillValid(user);
    await user.click(screen.getByRole("button", { name: "Kaydol ve karneye geç" }));

    await act(() => vi.advanceTimersByTimeAsync(REQUEST_TIMEOUT_MS));

    expect(await screen.findByRole("alert")).toHaveTextContent("Sunucuya ulaşılamıyor.");
    expect(screen.getByRole("button", { name: "Kaydol ve karneye geç" })).toBeEnabled();
  });
});
