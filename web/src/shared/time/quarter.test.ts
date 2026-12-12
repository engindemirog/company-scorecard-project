import { describe, expect, it } from "vitest";
import { calendarQuarterLabel } from "./quarter";

describe("calendarQuarterLabel (spec 0001, Gereksinim 2 — İstanbul takvim çeyreği)", () => {
  it.each([
    ["2026-12-12T09:00:00Z", "2026 Q4"],
    ["2026-12-31T20:59:59Z", "2026 Q4"], // İstanbul 23:59:59
    ["2026-12-31T21:00:00Z", "2027 Q1"], // İstanbul yeni yıl 00:00 — UTC hâlâ 2026
    ["2026-03-31T20:59:59Z", "2026 Q1"],
    ["2026-03-31T21:00:00Z", "2026 Q2"],
    ["2026-07-01T00:00:00Z", "2026 Q3"],
  ])("%s → %s", (iso, expected) => {
    expect(calendarQuarterLabel(new Date(iso))).toBe(expected);
  });
});
