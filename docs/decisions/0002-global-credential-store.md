# ADR 0002 — Kimlik bilgisi, giriş kısıtlaması ve oturum kayıtları kiracı-üstü bir depoda durur

- Status: Accepted
- Date: 2026-12-12

## Context
Giriş, kullanıcının hangi organizasyona ait olduğu bilinmeden yapılır: elimizde yalnız e-posta ve
parola vardır. Kayıt da e-postanın bütün organizasyonlarda tekil olduğunu kontrol etmek zorundadır
(spec 0002, Gereksinim 5). Oysa F-4 (`docs/architecture.md`) organizasyona ait her varlığın
`ITenantOwned` olmasını ve kiracı filtresiyle sorgulanmasını ister; filtreyi atlamak
(`IgnoreQueryFilters`, ham SQL) yasaktır. Giriş sorgusu bu kuralla yazılamaz. Tam ASP.NET Core
Identity paketi de kendi `IdentityDbContext` tabanını ve tablolarını getirir ve aynı kuralla çakışır.
Karar plan 0002 onayında (R-1, R-2) ürün sahibi tarafından kabul edildi.

## Decision
Kimlik bilgisi (e-posta, parola özeti), giriş kısıtlaması (başarısız deneme sayacı, kapanma) ve
oturum kayıtları kiracı-üstüdür: yalnız `CompanyScorecard.Identity.Credentials` ad alanında,
`TenantDbContext`'ten türemeyen tek DbContext olan `CredentialsDbContext`'te (`credentials` şeması)
durur. Bu kayıtlar kullanıcıya ait iş verisi taşımaz; kullanıcı kartı (ad, rol) kiracıya aittir ve
filtreli kalır. ASP.NET Core Identity'den yalnız parola özetleyicisi (`PasswordHasher<T>`, PBKDF2)
kullanılır; kayıt, kapanma ve oturum bu modülde yazılır.

## Consequences
- Giriş ve e-posta tekilliği filtre atlatmadan, düz bir sorguyla çalışır.
- F-4 mimari testleri istisnayı **adıyla** tanır: `TenantDbContext`'ten türemeyen DbContext ve
  `ITenantOwned` olmadan `OrganizationId` taşıyan tür yalnız bu ad alanında olabilir; başka her
  yerde test kırmızıdır. F-5 bu ad alanına yalnız Identity'nin erişmesini zaten zorlar.
- Bedel: kiracı-üstü bir depo, yanlış kullanılırsa başka organizasyonun kaydını döndürebilir.
  Bu yüzden depo yalnız e-posta/oturum kimliğiyle tek kayıt okur; listeleme sorgusu yoktur ve iş
  verisi bu ad alanına giremez.
- Identity'nin hazır kullanıcı yönetimi, kilit ve token sağlayıcıları kullanılmaz; kapanma ve oturum
  kuralları (spec 0002) burada yazılır ve testlerle korunur.
- `docs/security.md` "ASP.NET Core Identity" satırı bu ADR'ye işaret eder.

## Alternatives considered
- **Tam ASP.NET Core Identity (`UserManager` + EF depoları):** kendi DbContext tabanı ve
  `AspNetUsers` tablosu F-4 ile çakışır; kiracı filtresi ya eklenemez ya da girişte atlatılmak zorunda.
- **E-postadan organizasyonu bulan ayrı bir eşleme tablosu + filtreli kullanıcı tablosu:** eşleme
  tablosu yine kiracı-üstüdür; istisna küçülmez, yalnız iki tabloya bölünür.
- **Girişte geçici olarak tüm kiracıları açan bir bağlam:** filtreyi atlatmanın başka bir yolu;
  yasağın ruhuna aykırı ve yanlış kullanılması kolay.

## Revisit triggers
- Bir e-postanın birden fazla organizasyona üye olması (kurum seçimi) istendiğinde.
- Google/Microsoft ile giriş (OIDC) eklendiğinde harici giriş kayıtlarının yeri.
- Bu ad alanına iş verisi koyma ihtiyacı doğduğunda (doğmamalı).
