import { act, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { at, auth, sent } from "../test/auth";
import { FIXED_NOW, health } from "../test/health";
import { Root } from "./App";

async function openMenu() {
  at("/");
  const user = userEvent.setup();
  render(<Root now={FIXED_NOW} />);
  const chip = await screen.findByRole("button", { name: "Ayşe Yılmaz (Sahip)" });
  expect(chip).toHaveAttribute("aria-expanded", "false");
  await user.click(chip);
  expect(chip).toHaveAttribute("aria-expanded", "true");
  return { user, chip, menu: screen.getByRole("group", { name: "Kullanıcı menüsü" }) };
}

describe("UserMenu (spec 0002, S-10)", () => {
  beforeEach(() => {
    sent.length = 0;
    health.ok();
    auth.signedIn();
  });
  afterEach(() => at("/"));

  it("shows organization email and logout", async () => {
    const { menu } = await openMenu();

    expect(within(menu).getByText("Ayşe Yılmaz")).toBeInTheDocument();
    expect(within(menu).getByText("ayse@atlasmuhendislik.com.tr")).toBeInTheDocument();
    expect(within(menu).getByText("Atlas Mühendislik · Sahip")).toBeInTheDocument();
    expect(within(menu).getByRole("button", { name: "Çıkış yap" })).toBeInTheDocument();
  });

  it("Escape closes the menu and returns focus to the chip", async () => {
    const { user, chip } = await openMenu();
    await user.keyboard("{Escape}");

    expect(screen.queryByRole("group", { name: "Kullanıcı menüsü" })).not.toBeInTheDocument();
    expect(chip).toHaveFocus();
  });

  it("logout returns to login", async () => {
    auth.logoutOk();
    const { user, menu } = await openMenu();
    auth.signedOut();
    await user.click(within(menu).getByRole("button", { name: "Çıkış yap" }));

    expect(await screen.findByRole("heading", { name: "Giriş yapın" })).toBeInTheDocument();
    expect(window.location.pathname).toBe("/giris");
    expect(sent.find((s) => s.path === "logout")?.csrf).toBe("csrf-1");

    // Tarayıcının geri tuşu oturum açık ekranı geri getirmez.
    act(() => {
      window.history.pushState(null, "", "/");
      window.dispatchEvent(new PopStateEvent("popstate"));
    });
    expect(await screen.findByRole("heading", { name: "Giriş yapın" })).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Ayşe Yılmaz (Sahip)" })).not.toBeInTheDocument();
  });

  it("failed logout keeps the user signed in and says so", async () => {
    auth.logoutFails();
    const { user, menu } = await openMenu();
    await user.click(within(menu).getByRole("button", { name: "Çıkış yap" }));

    expect(await within(menu).findByRole("alert")).toHaveTextContent("Çıkış yapılamadı.");
    expect(screen.getByRole("button", { name: "Ayşe Yılmaz (Sahip)" })).toBeInTheDocument();
  });
});
