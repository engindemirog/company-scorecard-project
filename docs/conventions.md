# Conventions

> Bootstrap 2026-12-12'de görüşmeden dolduruldu. Buradaki her kural ya araçla zorlanır (tercih)
> ya da incelemede denetlenir.

## Language
- Chat language (interviews, sessions): Türkçe (`tr`)
- Document language (docs/, specs, plans, ADRs, review and verify reports): Türkçe (`tr`)
- Always English (protocol, not prose): ANEW core files, template headings and field labels,
  `Status:` values (Draft / Approved / In progress / Shipped), `Approved by / on:`, `Source:`.
- Code identifiers, branch names, commit messages: İngilizce. Kullanıcıya görünen metin Türkçe ve
  tek kaynakta toplanır (backend hata kodu → önyüzde Türkçe mesaj eşlemesi).
- Agent messages (handoff summaries, refusals, `Next:` lines): chat language; command names, file
  paths and protocol fields verbatim.

## Language & framework versions
- Backend: .NET 10 (LTS), C# 14, ASP.NET Core 10, EF Core 10 + Npgsql. SDK `global.json` ile sabit.
- Veritabanı: PostgreSQL 18 (geliştirmede Docker, testte Testcontainers).
- Önyüz: Node 26 (LTS) + npm, React 19, TypeScript 5 (`strict`), Vite; TanStack Query, React Router, Recharts.
- Excel okuma: ClosedXML. Test: xUnit v3, ArchUnitNET, Testcontainers.PostgreSql, Vitest, React Testing Library, MSW.

## Naming
- C#: standart .NET kuralları; kök isim alanı `CompanyScorecard.<Modül>`; async metotlar `Async` ile biter.
- Veritabanı: snake_case adlar, modül başına şema (`pipeline.quote_revision`).
- TypeScript: bileşen dosyaları `PascalCase.tsx`, diğerleri `kebab-case.ts`; özellik klasörleri Türkçe ASCII (`teklif-hatti`).
- Testler: `Davranis_Kosul_Beklenen` (örn. `Allocate_FiveInstallments_RemainderOnLast`); iş kuralı
  testi `[Trait("BR","BR-8")]` taşır; integration testleri `[Trait("Category","Integration")]`.
- Commit scope'ları: `identity`, `customers`, `pipeline`, `jobs`, `expenses`, `targets`,
  `scorecard`, `import`, `audit`, `digest`, `web`, `infra`, `docs` (`docs/git.md`).

## Error handling
- İş kuralı ihlali istisna fırlatmaz: `Result`/`Result<T>` + sabit hata kodu (`quote.lost_reason_required`).
- API bunları RFC 9457 ProblemDetails'e çevirir (400/404/409/422) ve `code` alanını taşır.
- Beklenmeyen hata: tek bir global handler, 500 + `traceId`; yığın izi, SQL ve iç ayrıntı kullanıcıya gitmez.
- Başka organizasyonun kaydı 404'tür (403 değil) — varlığı sızdırılmaz.

## Data rules
- **Para:** backend `decimal`, veritabanı `numeric(18,2)`; `double`/`float` yasak. API tutarı string
  ondalık taşır (`"1100000.00"`). Önyüz para üzerinde hesap yapmaz; toplamları sunucu hesaplar.
- **Dağıtım yuvarlaması:** N eşit taksitte kuruş farkı son taksite eklenir (BR-8 kuruşu kuruşuna tutar).
- **Dönem:** `Period` değer tipi (`YYYY-MM`); serbest string olarak dolaşmaz.
- **Tarih/saat:** iş tarihleri `DateOnly`; olay zamanları UTC `timestamptz`. "Bugün" organizasyonun
  saat diliminde (varsayılan `Europe/Istanbul`) ve yalnız enjekte edilen `TimeProvider` ile;
  `DateTime.Now`/`UtcNow` doğrudan çağrılmaz.
- **Kimlikler:** teknik anahtar UUIDv7; görünen numaralar (`TKF-2026-041`, `İŞ-055`) organizasyon içinde tekil ayrı alanlar.
- Yalnız eklenen varlıklar (QuoteRevision, EventLog, hedef sürümleri) için update/delete yolu yoktur.

## Known traps
- E-posta karşılaştırması `ToUpperInvariant` ile normalize edilir; tr-TR kültüründe `ToUpper` "i"yi "İ" yapar ve aynı e-posta iki hesap açar — from spec 0002, plan R-8
- Zamanlama eşitleyici sahte parola özeti scoped serviste örnek alanında (`Lazy`) tutulursa her istekte yeniden hesaplanır ve süre farkı e-postanın kayıtlı olduğunu ele verir — süreç başına bir kez (static) üretilir — from spec 0002, review round 1 (H-1)
- Npgsql bağlantı dizesinde `Include Error Detail` açılmaz: benzersizlik ihlalinin ayrıntısında e-posta gibi anahtar değerler loglara düşer — from spec 0002, review round 1 (I-2)
- Antiforgery çerezi `SecurePolicy = Always` iken düz HTTP isteğinde `GetAndStoreTokens` istisna atar (500); HTTPS adresli test istemcisi bunu gizler. Yerel çalıştırma HTTPS'tedir; TLS'i sonlandıran vekil arkasında istek şeması iletilir — from spec 0002, VERIFY round 1 (M-1)
- Kültüre bağlı `ToUpper`/`ToLower`/`Compare` "i"yi "İ" yapar (Türkçe I) — kod, durum ve anahtar karşılaştırmasında `Ordinal`/`InvariantCulture` — from bootstrap 2026-12-12
- EF Core `IgnoreQueryFilters()` ve ham SQL kiracı filtresini atlar — ikisi de yasak; gerekirse ADR — from bootstrap 2026-12-12
- Npgsql `timestamptz`'e UTC olmayan `DateTime` yazınca hata verir — zamanı her zaman UTC üret — from bootstrap 2026-12-12
- EF Core isimsiz `HasQueryFilter` aynı varlıkta ikinci çağrıda öncekini ezer — kiracı filtresi isimlidir (`TenantDbContext.TenantFilterName` = "tenant"); başka filtreler de isimli eklenir — from spec 0001, review round 1 (M-1)
- `git commit -- <yollar>` adlandırılan yolların çalışma ağacındaki halini alır: diskte duran bir dosyanın `git rm --cached` ile hazırlanan silinmesi düşer — izlemeden çıkarmayı yol vermeden, index'ten commit'le — from spec 0001, review round 2 (L-1)
- JavaScript `number` büyük tutarlarda hassasiyet kaybeder — tutar API'de string taşınır, önyüz hesap yapmaz — from bootstrap 2026-12-12

## Enforced by tooling
- C#: `<Nullable>enable</Nullable>`, `TreatWarningsAsErrors`, .NET analizörleri, `dotnet format --verify-no-changes`.
- Mimari: F-1…F-5 ve "her uç noktada rol politikası" ArchUnitNET testleri.
- TypeScript: `strict`, ESLint (F-6 import sınırları, `react/no-danger`), Prettier, `tsc --noEmit`.
- (Walking skeleton bunları `scripts/check.conf`'ta etkinleştirir.)
