# Spec 0001 — Walking skeleton: Karne kabuğu, sistem durumu, kiracı filtresi iskeleti

- Status: In progress
- Mode: lite
- Plan: `specs/plans/0001-plan.md`
- Self-critique: done

## Intent
Geliştirme ekibi, Şirket Karnesi'nin ilk iş özelliği yazılmadan önce sistemin uçtan uca —
arayüz, API, veritabanı ve doğrulama hattı — ayağa kalktığını görmek istiyor. Bu dilim iş değeri
taşımaz; değeri, sonraki her özelliğin üzerine kurulacağı iskeleti, otomatik kontrolleri
(`scripts/check`) ve kiracı izolasyonu temelini kanıtlanmış halde bırakmasıdır. Başarı: kullanıcı
tarayıcıda brief'teki görünüme uygun, boş durumdaki Karne kabuğunu ve API ile veritabanının
çalıştığını görür; `./scripts/check` gerçek adımlarla yeşildir; bir organizasyonun verisini
başka bir organizasyonun göremediği testle kanıtlanmıştır. Bilinçli olarak yapılmayan: giriş /
kimlik doğrulama, karne hesapları, herhangi bir iş verisi ekranı veya veri dönen uç nokta.

## Requirements
1. Uygulama açıldığında Karne kabuğu görünür: sol menüde sırasıyla Karne, Teklif Hattı, İşler ve
   Gelir, Giderler, Hedefler, Ayarlar. Yalnız Karne etkindir; diğerleri "yakında" etiketiyle
   pasiftir ve tıklanamaz.
2. Karne sayfası başlığı "Karne — <yıl> Q<çeyrek>" biçimindedir; çeyrek
   organizasyonun saat dilimindeki (varsayılan Europe/Istanbul) "bugün"ün takvim çeyreğidir; mali
   yıl ayarı geldiğinde mali yıla göre hesaplanır (ayrı spec).
3. Sayfa "Çeyreğin durumu" başlığını, "Tüm tutarlar KDV hariç" notunu, dört kahraman sayı kartını
   (Q4 HEDEFİ → GERÇEKLEŞEN, AÇIK TEKLİF HATTI, BU AY GELİR − GİDER, GECİKEN TAHSİLAT), aylık
   hedef/gerçekleşme grafik alanını, Geciken Tahsilatlar ve Gider Dağılımı bölümlerini boş
   durumda gösterir. Hiçbir sayı uydurulmaz.
4. Sayfa, sistemin durumunu gösterir: API çalışıyor / ulaşılamıyor; veritabanı çalışıyor /
   ulaşılamıyor / bilinmiyor (API'ye ulaşılamadığında).
   Durum yalnız sayfa açılışında ve "Tekrar dene" ile kontrol edilir (periyodik kontrol yok);
   5 saniye içinde yanıt gelmeyen bileşen "ulaşılamıyor" sayılır; yeniden kontrol sürerken
   yükleniyor durumu (S-2) gösterilir.
5. API veya veritabanına ulaşılamadığında kabuk yine açılır, bir uyarı nedeni söyler ve
   "Tekrar dene" kontrolü yeniden çalıştırır.
6. Sistem durumu yanıtı yalnız bileşen başına çalışıyor/ulaşılamıyor bilgisini verir; bağlantı
   bilgisi, hata metni, sürüm veya organizasyon verisi içermez.
   Sistem durumu girişsiz erişilebilir (organizasyon verisi ve iç ayrıntı taşımadığı için).
7. Organizasyona ait her kayıt türü yalnız o organizasyonun bağlamında görülebilir: A
   organizasyonunun bağlamında B'nin hiçbir kaydı görünmez.
8. Organizasyon bağlamı olmadan organizasyona ait veri sorgulanamaz: sonuç boş liste değil, hatadır.
   Bu bir programlama hatasıdır: kullanıcıya iç ayrıntısız 500 + `traceId` döner; loga kişisel
   veri içermeden "tenant context missing" yazılır.
9. `./scripts/check` (full ve `--fast`) bootstrap'ta planlanan gerçek adımları çalıştırır ve
   yeşildir; F-1…F-6 mimari kuralları check içinde çalışır.

## User experience
- Flow: kullanıcı uygulamanın adresini açar → Karne kabuğu yüklenir → sistem durumu kontrol edilir
  → sağlıklıysa boş durumdaki karne, değilse uyarı ve "Tekrar dene".
- States (mockup artboard'ları):
  - S-1 Sağlıklı, boş durum — API ✓, Veritabanı ✓; kartlarda "—" ve "Henüz veri yok".
  - S-2 Yükleniyor — "Sistem durumu: kontrol ediliyor…", kartlarda iskelet çubuklar.
  - S-3 API'ye ulaşılamıyor — kırmızı uyarı + "Tekrar dene"; Veritabanı "— bilinmiyor".
  - S-4 Veritabanına ulaşılamıyor — API ✓, Veritabanı ✕, kırmızı uyarı + "Tekrar dene".
  - S-5 Telefon (375 px) — menü gizli, "Menüyü aç" düğmesi; kartlar alt alta.
  - Yetki yok durumu: yok — bu dilimde giriş ve rol yok.
- Design reference: Claude artifact "Şirket Karnesi — Spec 0001 Karne kabuğu mockup",
  https://claude.ai/artifact/4gLZa1HkaZV4iMJk39svku — **version `1797065141-b212`** (ADR-0001).
  Görsel dil: `docs/brief/sirket-karnesi-domain-brief.pdf` §5, Ekran 1.
- Accessibility: menü ve düğmeler klavyeyle gezilebilir; pasif öğeler ekran okuyucuya "yakında"
  / devre dışı olarak okunur; sistem durumu değişimi canlı bölge olarak duyurulur, hata uyarısı
  `alert` olarak; metin kontrastı WCAG AA; sayfa dili `tr`; dokunma hedefleri ≥ 44 px.
  Desteklenen tarayıcılar: Chrome, Edge, Firefox, Safari — son iki sürüm.

## Constraints & out of scope
- Sensitive area: Kiracı izolasyonu
- Teknoloji ve sürümler `docs/conventions.md`; mimari ve F-1…F-6 `docs/architecture.md`.
- Bu makinede .NET 10 SDK kurulu değil — PLAN kapısında doctor'ın profil kararıyla (R-13) ele alınır.
- Out of scope: giriş / kimlik doğrulama / roller; organizasyon oluşturma arayüzü; gerçek karne
  hesapları ve veri dönen uç noktalar; diğer beş ekranın içeriği; Excel içe aktarımı; e-posta
  özeti; canlı ortama dağıtım (deployment).
- Size: 11 kabul kriteri (önerilen sınırın biraz üstü).
  Split: proposed 0001 (kabuk + check) and 0002 (kiracı filtresi); kept as one — Engin Demirog,
  walking skeleton tek yetenektir ve kiracı filtresi onun güvenlik temelidir; AC-9…AC-11 altyapı kanıtıdır.

## Acceptance criteria
- [ ] AC-1 — Sağlıklı sistemde uygulama açıldığında menü altı öğeyi sırasıyla gösterir; Karne etkin (geçerli sayfa), diğer beşi "yakında" etiketli, pasif ve tıklanamaz (S-1).
- [ ] AC-2 — Sağlıklı sistemde sistem durumu "API ✓ çalışıyor" ve "Veritabanı ✓ çalışıyor" gösterir (S-1).
- [ ] AC-3 — Boş durumda dört kahraman kart "—" ve "Henüz veri yok", grafik alanı "Henüz grafik yok", Geciken Tahsilatlar "Geciken tahsilat yok.", Gider Dağılımı "Henüz gider girilmedi." gösterir; başlık Gereksinim 2'deki biçimdedir (S-1).
- [ ] AC-4 — Durum kontrolü sürerken (açılışta ve "Tekrar dene" sonrasında) "Sistem durumu: kontrol ediliyor…" ve kartlarda iskelet çubuklar görünür (S-2).
- [ ] AC-5 — API 5 saniye içinde yanıt vermediğinde ya da ulaşılamadığında kabuk açılır, "API'ye ulaşılamıyor." uyarısı ve "Tekrar dene" görünür, veritabanı "— bilinmiyor" gösterilir; "Tekrar dene" kontrolü yeniden çalıştırır (S-3).
- [ ] AC-6 — API çalışıp veritabanına ulaşılamadığında "Veritabanına ulaşılamıyor." uyarısı, API ✓ ve Veritabanı ✕ görünür (S-4).
- [ ] AC-7 — 375 px genişlikte menü gizlidir, "Menüyü aç" düğmesi menüyü açar, kartlar alt alta dizilir ve yatay kaydırma oluşmaz (S-5).
- [ ] AC-8 — Erişilebilirlik: menü ve düğmeler yalnız klavyeyle kullanılabilir; pasif öğeler devre dışı olarak duyurulur; uyarı `alert`, durum canlı bölgedir; sayfa dili `tr`; otomatik erişilebilirlik denetiminde ihlal yoktur.
- [ ] AC-9 — Sistem durumu yanıtı, veritabanı çalışmazken bile yalnız bileşen başına durum içerir; bağlantı bilgisi, hata metni, yığın izi ya da sürüm içermez.
- [ ] AC-10 — A ve B organizasyonlarının kayıtları varken A bağlamında yapılan sorgu yalnız A'nınkileri, B bağlamında yalnız B'ninkileri döndürür; organizasyon bağlamı olmadan yapılan sorgu hata verir ve API iç ayrıntısız 500 + `traceId` döndürür; kiracı filtresi olmayan organizasyona ait bir kayıt türü mimari testinde kırmızıdır (F-4).
- [ ] AC-11 — `./scripts/check` ve `./scripts/check --fast` gerçek adımlarla yeşildir; residue testi iki profilde temizdir; F-1…F-6'nın her biri check'te çalışır ve bilerek yapılan bir ihlal check'i kırmızıya çevirir; adımlar etkinleştirilirken test sayısı korunur.

## Definition of Done
- [ ] Every acceptance criterion mapped to proof (test or reproducible observation)
- [ ] `scripts/check` green
- [ ] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [ ] Docs / ADRs updated if behavior or architecture changed
- [ ] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 0 (onaydan sonra içerik değişmedi; yalnız Status → In progress) |
| Fix rounds | 4 (fix-1…fix-3 review, fix-4 VERIFY) · 4 review + 2 VERIFY turu |
| Review findings: real / noise / deferred | 7 / 4 / 5 (B-8…B-12) |
| Regressions introduced | 0 (fix-1 L-1 eksik uygulandı, review round 2 yakaladı) |
| Bugs escaped to production | 0 (henüz üretimde değil) |
