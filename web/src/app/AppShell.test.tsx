import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { FIXED_NOW, health } from "../test/health";
import { setViewportNarrow } from "../test/setup";
import { App } from "./App";

describe("AppShell", () => {
  it("renders six menu items, only Karne active", async () => {
    health.ok();
    render(<App now={FIXED_NOW} />);

    const nav = screen.getByRole("navigation", { name: "Ana menü" });
    const items = within(nav).getAllByRole("link");
    expect(items.map((i) => i.textContent?.replace("yakında", "").trim())).toEqual([
      "Karne",
      "Teklif Hattı",
      "İşler ve Gelir",
      "Giderler",
      "Hedefler",
      "Ayarlar",
    ]);
    expect(items[0]).toHaveAttribute("aria-current", "page");
    expect(items[0]).toHaveAttribute("href", "/");
    for (const item of items.slice(1)) {
      expect(item).toHaveAttribute("aria-disabled", "true");
      expect(item).not.toHaveAttribute("href");
      expect(item).toHaveTextContent("yakında");
      expect(item).not.toHaveAttribute("aria-current");
    }
    expect(await screen.findByText("API ✓ çalışıyor")).toBeInTheDocument();
  });

  it("narrow viewport hides menu, button opens it", async () => {
    setViewportNarrow(true);
    health.ok();
    const user = userEvent.setup();
    render(<App now={FIXED_NOW} />);

    expect(screen.queryByRole("navigation", { name: "Ana menü" })).not.toBeInTheDocument();
    const button = screen.getByRole("button", { name: "Menüyü aç" });
    expect(button).toHaveAttribute("aria-expanded", "false");

    await user.click(button);

    expect(screen.getByRole("navigation", { name: "Ana menü" })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Menüyü kapat" })).toHaveAttribute("aria-expanded", "true");
  });

  it("wide viewport shows menu without a menu button", () => {
    health.ok();
    render(<App now={FIXED_NOW} />);

    expect(screen.getByRole("navigation", { name: "Ana menü" })).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Menüyü aç" })).not.toBeInTheDocument();
  });
});
