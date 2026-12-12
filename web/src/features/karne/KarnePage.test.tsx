import { render, screen, within } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { App } from "../../app/App";
import { FIXED_NOW, health } from "../../test/health";

describe("KarnePage", () => {
  it("empty states", async () => {
    health.ok();
    render(<App now={FIXED_NOW} />);
    await screen.findByText("Veritabanı ✓ çalışıyor");

    expect(screen.getByText("Karne — 2026 Q4")).toBeInTheDocument();
    expect(screen.getByRole("heading", { level: 1, name: "Çeyreğin durumu" })).toBeInTheDocument();
    expect(screen.getByText("Tüm tutarlar KDV hariç")).toBeInTheDocument();
    for (const label of ["Q4 HEDEFİ → GERÇEKLEŞEN", "AÇIK TEKLİF HATTI", "BU AY GELİR − GİDER", "GECİKEN TAHSİLAT"]) {
      const card = screen.getByRole("region", { name: label });
      expect(within(card).getByText("—")).toBeInTheDocument();
      expect(within(card).getByText("Henüz veri yok")).toBeInTheDocument();
    }
    const chart = screen.getByRole("region", { name: "AYLIK HEDEF VS GERÇEKLEŞME — SON 6 AY" });
    expect(within(chart).getByText("Henüz grafik yok")).toBeInTheDocument();
    expect(
      within(screen.getByRole("region", { name: "GECİKEN TAHSİLATLAR" })).getByText("Geciken tahsilat yok."),
    ).toBeInTheDocument();
    expect(
      within(screen.getByRole("region", { name: "GİDER DAĞILIMI" })).getByText("Henüz gider girilmedi."),
    ).toBeInTheDocument();
    expect(screen.queryAllByTestId("skeleton")).toHaveLength(0);
  });

  it("hero card label follows the current quarter", async () => {
    health.ok();
    // 31 Aralık 2026 22:30 UTC = 1 Ocak 2027 01:30 İstanbul → 2027 Q1
    render(<App now={() => new Date("2026-12-31T22:30:00Z")} />);
    await screen.findByText("Veritabanı ✓ çalışıyor");

    expect(screen.getByText("Karne — 2027 Q1")).toBeInTheDocument();
    expect(screen.getByRole("region", { name: "Q1 HEDEFİ → GERÇEKLEŞEN" })).toBeInTheDocument();
    expect(screen.queryByText("Q4 HEDEFİ → GERÇEKLEŞEN")).not.toBeInTheDocument();
  });
});
