# Architecture

> Bootstrap 2026-12-12'de görüşmeden dolduruldu. Ajanlar plan yazmadan önce bu dosyayı okur.

## System overview
Şirket Karnesi çok kiracılı bir SaaS'tır: tek bir ASP.NET Core (.NET 10) uygulaması, tek bir
PostgreSQL 18 veritabanı (modül başına bir şema) ve React 19 + TypeScript SPA önyüz. Tarz:
**modüler monolit** — modüller birbirini yalnız `<Modül>.Contracts` projeleri üzerinden görür.
Gerekçe: kurum başına ≤10 kullanıcı ve ≤2.000 teklif/yıl ölçeğinde dağıtık sistem yalnız maliyettir;
net modül sınırları ileride bölmeyi mümkün kılar (karar: bootstrap görüşmesi, 2026-12-12).
Performans hedefi: karne < 2 sn. Mobilde v1'de yalnız karne ekranı responsive.

## Modules / components and ownership

| Module | Single responsibility | Owns |
|---|---|---|
| Identity | Organizasyon (kiracı), kullanıcı, rol, giriş (parola + Google/Microsoft OIDC) | Organization, User, kimlik bilgileri |
| Customers | Hafif müşteri kartı | Customer |
| Pipeline | Teklif yaşam döngüsü, revizyon zinciri, kazanma oranı | Quote, QuoteRevision |
| Jobs | İş, gelir planına dağıtım, tahsilat, kısmi tahsilat bölmesi | Job, RevenueLine |
| Expenses | Gider, tekrarlı gider projeksiyonu | Expense |
| Targets | Aylık hedef, roll-up, hedef tarihçesi | Target (+ sürümleri) |
| Scorecard | Karne hesapları — yalnız okur | — |
| Import | Excel'den müşteri, açık teklif, gider aktarımı | — (diğer modüllerin Contracts'ını çağırır) |
| Audit | Yalnız eklenen olay kaydı | EventLog |
| Digest | Haftalık karne e-posta özeti | Gönderim kaydı |

Önyüz: `web/src/features/<karne|teklif-hatti|isler|giderler|hedefler|ice-aktarim|ayarlar>`,
ortak parçalar `web/src/shared` (tipli API istemcisi `web/src/shared/api`).

## Communication rules
- Modüller arası çağrı yalnız in-process ve yalnız `<Modül>.Contracts` arayüzleri üzerinden.
- Teklif KAZANILDI → Pipeline, `Jobs.Contracts` ile İş'i **aynı veritabanı işleminde** açar (BR-5);
  yarım zincir oluşamaz.
- Her durum geçişi, revizyon, hedef değişikliği ve satır bölme olay kaydına `Audit.Contracts`
  üzerinden aynı işlemde yazılır.
- Scorecard ve Digest diğer modüllerin yalnız sorgu servislerini çağırır.
- Bir modülün başka modülün tablosuna/şemasına doğrudan erişmesi yasaktır.
- Mesaj kuyruğu yok; arka plan işi (haftalık özet) uygulama içinde zamanlanır.

## Forbidden dependencies (make them testable)
Backend kuralları ArchUnitNET testleri, önyüz kuralı ESLint import kuralları olarak `scripts/check`te çalışır.
- **F-1:** Bir modül başka bir modüle yalnız `<Modül>.Contracts` üzerinden referans verir; `.Contracts` hiçbir uygulama projesine referans vermez.
- **F-2:** Domain katmanı EF Core'a ve ASP.NET Core'a referans vermez.
- **F-3:** Scorecard modülünde yazma komutu ve `SaveChanges` çağrısı yoktur.
- **F-4:** Organizasyona ait her varlık `ITenantOwned` uygular; kiracı filtresi olmayan DbContext testte kırmızıdır. Tek istisna kiracı-üstü kimlik deposudur: `CompanyScorecard.Identity.Credentials` (ADR-0002).
- **F-5:** Kimlik bilgisi (parola, harici giriş) tablolarına yalnız Identity erişir.
- **F-6:** Önyüzde bir özellik klasörü başka bir özellik klasörünü import etmez; API'ye yalnız `web/src/shared/api` ile erişilir.

## Deliberately out of scope
- Mikroservis, mesaj kuyruğu, ayrı okuma veritabanı (CQRS), sunucu tarafı render, on-prem kurulum.
- v1 ürün kapsamı dışı: muhasebe entegrasyonu (Paraşüt/Logo — v2), çoklu para birimi (v3),
  teklif PDF üretimi, aktivite/görev takibi, dış API, bildirimler, SSO (v2), senaryo/projeksiyon
  analizi (v3), faturalama/fiyatlama, tahakkuk esası, KDV dahil gösterim, ay kilidi.
