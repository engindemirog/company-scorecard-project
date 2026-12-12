import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import axe from "axe-core";
import { describe, expect, it } from "vitest";
import { FIXED_NOW, health } from "../test/health";
import { setViewportNarrow } from "../test/setup";
import { App } from "./App";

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
});
