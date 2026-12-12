/** Organizasyonun varsayılan saat dilimi (docs/conventions.md, Data rules). */
export const DEFAULT_TIME_ZONE = "Europe/Istanbul";

/**
 * "<yıl> Q<çeyrek>" — verilen anın organizasyon saat dilimindeki takvim çeyreği (spec 0001, Gereksinim 2).
 * Mali yıl ayarı geldiğinde mali yıla göre hesaplanır (ayrı spec).
 */
export function calendarQuarterLabel(now: Date, timeZone: string = DEFAULT_TIME_ZONE): string {
  const parts = new Intl.DateTimeFormat("en-US", { timeZone, year: "numeric", month: "numeric" }).formatToParts(now);
  const year = Number(parts.find((p) => p.type === "year")?.value);
  const month = Number(parts.find((p) => p.type === "month")?.value);
  return `${year} Q${Math.ceil(month / 3)}`;
}
