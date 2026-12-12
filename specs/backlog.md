# Backlog — deferred findings

Findings triaged as **defer**: real, but fixed later by decision (`workflows/feature-development.md`,
step 7) — a human's, or `auto` by the Approvals rule (a Low/Info finding still reported after
fix-2 lands here with `Deferred by: auto`). Nothing lands here without that decision; noise is rejected in the triage record, not parked here.

- A criterion moved out at the ship gate (R-08, `→ moved to B-<n>`) lands here too, by the
  human's ship decision; the entry names the spec and criterion.
- One entry per finding, newest last. Delete the entry in the commit of the work that closes it.
- An entry that grows into new behavior becomes a spec (`specs/active/`), not a fix.

<!-- Format (labels stay English):
- **B-<n>** — <finding, one line> — Source: spec <NNNN>, review round <n> (<file:line>) — Severity: <…>
  — Recommendation: <the reviewer's action> — Deferred by: <name, or auto>, <YYYY-MM-DD>, <why>
  A decision deferred at bootstrap (its REPORT) uses Source: bootstrap <YYYY-MM-DD>.
-->

- **B-1** — Tahakkuk (hak ediş) esası parametresi; v1 yalnız nakit esası (BR-10) — Source: bootstrap 2026-12-12 — Severity: Info — Recommendation: pilot ihtiyaç gösterirse spec — Deferred by: Engin Demirog, 2026-12-12, iki hesap yolu pilotsuz maliyetli
- **B-2** — Ay kapanışı kilidi; v1 serbest + EventLog (BR-17) — Source: bootstrap 2026-12-12 — Severity: Info — Recommendation: pilot geri bildirimiyle karar — Deferred by: Engin Demirog, 2026-12-12, brief §9
- **B-3** — Gelir dışı hedef metrikleri (yeni iş sayısı, marj, tahsilat oranı) — Source: bootstrap 2026-12-12 — Severity: Info — Recommendation: v2 değerlendirmesi — Deferred by: Engin Demirog, 2026-12-12, v1 yalnız tahsil edilen gelir
- **B-4** — Fiyatlama modeli (kurum başı / kullanıcı başı) ve faturalama — Source: bootstrap 2026-12-12 — Severity: Info — Recommendation: satış kararı; v1 kodunu etkilemez — Deferred by: Engin Demirog, 2026-12-12, iş kararı
- **B-5** — KDV dahil (brüt) gösterim tercihi — Source: bootstrap 2026-12-12 — Severity: Info — Recommendation: pilot ihtiyaç gösterirse parametre — Deferred by: Engin Demirog, 2026-12-12, muhasebe sınırıyla tutarlılık
- **B-6** — e2e testi (kritik zincir) — Source: bootstrap 2026-12-12 — Severity: Info — Recommendation: pilot sonrası ADR ile yeniden değerlendir — Deferred by: Engin Demirog, 2026-12-12, zincir integration katmanında kanıtlanıyor
- **B-7** — KVKK: organizasyon verisinin dışa aktarımı ve silinmesi — Source: bootstrap 2026-12-12 — Severity: Medium — Recommendation: canlı müşteri verisinden önce spec — Deferred by: Engin Demirog, 2026-12-12, v1 kapsamına girer ama ilk dilim değil
- **B-8** — "API 500 + traceId" kanıtı gerçek API hattından geçmiyor (sonda kendi UseExceptionHandler'ını kurar); "tenant context missing" log satırı assert edilmiyor — Source: spec 0001, review round 1 (`tests/CompanyScorecard.Api.IntegrationTests/ScorecardApiFactory.cs:45-54`, `src/CompanyScorecard.Api/Errors/GlobalExceptionHandler.cs:25-28`) — Severity: Low — Recommendation: kiracıya ait ilk gerçek uç noktayı getiren spec'te gerçek hat üzerinden 500 testi + test-içi ILoggerProvider ile log assert'i — Deferred by: Engin Demirog, 2026-12-12, AC-10 metni karşılanıyor; boşluk ilk gerçek uç noktayla kapanır
- **B-9** — Test determinizmi: Vitest'te `tr-TR` locale, backend test projelerinde `tr-TR` kültür ayarı yok (docs/testing.md) — Source: spec 0001, review round 1 (`web/vitest.config.ts:5`) — Severity: Info — Recommendation: kültüre duyarlı ilk kodla birlikte ekle — Deferred by: Engin Demirog, 2026-12-12, bugünkü kod kültürden bağımsız
- **B-10** — Yazma tarafında kiracı koruması yok: SaveChanges'ta eklenen/değişen ITenantOwned kaydın OrganizationId'si bağlama eşit olmalı — Source: spec 0001, review round 1 (`src/CompanyScorecard.SharedKernel/Persistence/TenantDbContext.cs`) — Severity: Info — Recommendation: yazma yapan ilk spec'te SaveChanges koruması + testi — Deferred by: Engin Demirog, 2026-12-12, bu dilimde yazma uç noktası yok
- **B-11** — Renk kontrastı check içinde denetlenmiyor: `Accessibility.test.tsx` jsdom'da axe `color-contrast` kuralını kapatıyor; ihlal yalnız gerçek tarayıcıda görülüyor — Source: spec 0001, VERIFY round 1 (M-1'in yan boşluğu) — Severity: Medium — Recommendation: gerçek tarayıcıda çalışan bir test katmanı (headless) gelince axe `color-contrast` dahil check'e eklenir; mockup renkleri de AA'ya göre gözden geçirilir — Deferred by: Engin Demirog, 2026-12-12
- **B-12** — AC-7 "375 px'te yatay kaydırma yok / kartlar alt alta" check'te kanıtlanmıyor; yalnız ekran görüntüsü ve VERIFY ölçümü var (plan R-3) — Source: spec 0001, VERIFY round 1 (L-1) — Severity: Low — Recommendation: B-11 ile aynı gerçek tarayıcı katmanında `scrollWidth <= clientWidth` ve kart konumu testi — Deferred by: Engin Demirog, 2026-12-12
- **B-13** — Uygulamanın CSS token'ları "Şirket Karnesi" design system'den ayrışıyor (menü 220/232 px, `--ink-3` #64748b ↔ `ink-muted` #5b697e, token adları) — Source: spec 0002 ANALYZE (mockup design system kararı) — Severity: Low — Recommendation: `web/src/styles.css` token'larını design system adları ve değerleriyle hizalayan ayrı bir refactor; görsel değişiklik ekran görüntüsüyle kanıtlanır — Deferred by: Engin Demirog, 2026-12-12, 0002 kapsamı dışında
- **B-14** — KVKK aydınlatma metni ve kayıt formundaki bağlantısı yok; kayıt kişisel veri (ad, e-posta) topluyor — Source: spec 0002 self-critique — Severity: Medium — Recommendation: metin hukuk tarafından yazılır; kayıt formuna bağlantı ve kabul kaydı ayrı spec ile, pilottan önce — Deferred by: Engin Demirog, 2026-12-12, metin henüz yok
