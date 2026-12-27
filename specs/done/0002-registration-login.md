# Spec 0002 — Kayıt ve giriş

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0002-plan.md`
- Self-critique: done

## Intent
Şirket Sahibi, Şirket Karnesi'ni kimseye ihtiyaç duymadan açmak istiyor: kurumunu kaydeder, e-posta ve
parolasıyla girer ve yalnız kendi kurumunun karnesini görür. Bugün uygulamada gerçek bir kullanıcı ve
kurum bağlamı yok; bu spec ile her istek oturumdaki kullanıcının kurumuna bağlanır. Başarı: iki ayrı kurum
kaydolur, her biri yalnız kendi verisini görür; hatalı ve kötü niyetli girişler bir hesabın ya da e-postanın
varlığını ele vermez. Bilerek yapılmayanlar: ekip daveti ve roller (spec 0003), Google/Microsoft ile giriş,
e-posta doğrulama, parola sıfırlama, kurum ayarlarının değiştirilmesi, birden fazla kuruma üyelik.

## Requirements
1. Herkes kayıt sayfasından kurum kaydı yapabilir. Kayıt; kurum adı, ad soyad, e-posta ve parola ister.
   Kaydı yapan kişi kurumun **Sahip** rolündeki ilk kullanıcısı olur. Kurum adı tekil değildir; farklı
   kurumlar aynı adı taşıyabilir.
2. Yeni kurum varsayılan ayarlarla açılır: para birimi Türk lirası, mali yıl başlangıcı Ocak, saat dilimi
   Europe/Istanbul. Kayıt formu bunları bilgi olarak gösterir; değiştirmek bu spec'te yoktur.
3. Başarılı kayıttan sonra kullanıcı oturum açmış olarak karneye gelir; ayrıca giriş yapmaz.
4. Kayıt alanlarının kuralları:
   - Dört alan da zorunludur; baştaki ve sondaki boşluklar kırpılır, yalnız boşluktan oluşan değer boş sayılır.
   - Kurum adı ve ad soyad en fazla 100 karakter; e-posta en fazla 254 karakter ve `ad@alanadi.uzanti` biçiminde.
   - Parola en az 12, en fazla 128 karakter. Başka karakter sınıfı (büyük harf, rakam, simge) zorunlu değildir.
   - Sızdırılmış parola listelerinde geçen bir parola reddedilir.
   - Hatalar alanın altında yazılır; geçersiz bir alan varken kayıt yapılmaz.
5. Bir e-posta tek bir kullanıcıya ve tek bir kuruma aittir. E-postalar büyük/küçük harf duyarsız
   karşılaştırılır. Kayıtlı bir e-postayla yeniden kayıt denenirse yeni kurum açılmaz ve e-postanın kayıtlı
   olduğunu doğrulamayan genel bir mesaj gösterilir.
6. Kayıtlı kullanıcı e-posta ve parolasıyla giriş yapar ve karneye gelir. Hatalı parola ile kayıtlı olmayan
   e-posta aynı mesajı ve aynı yanıtı alır. Oturumu açık kullanıcı giriş ya da kayıt sayfasını açarsa
   doğrudan karneye gider.
7. Aynı e-postayla art arda 5 başarısız denemeden sonra o e-postayla giriş 15 dakika kapanır; bu sürede
   doğru parola da kabul edilmez. Başarılı giriş sayacı sıfırlar. Kayıtlı olmayan bir e-posta da aynı
   davranışı ve aynı mesajı görür. Ayrıca aynı istemci adresinden giriş ve kayıt istekleri dakikada 20 ile
   sınırlıdır; aşılınca "Çok fazla istek. Biraz sonra tekrar deneyin." gösterilir. E-posta bazlı kapanmanın
   bir başkasının girişini 15 dakika engelleyebilmesi v1 için kabul edilmiş bir risktir.
8. Oturum 8 saat hareketsizlikten sonra sona erer; uygulamayı kullanmak süreyi yeniler. Kullanımdan
   bağımsız olarak bir oturum en fazla 7 gün sürer. Süresi dolmuş oturumla korumalı bir sayfa açılırsa kullanıcı giriş sayfasına gider, "Oturumunuz sona erdi." mesajını
   görür ve girişten sonra açmak istediği sayfaya döner. Dönüş yalnız uygulamanın kendi sayfalarına olur.
9. Oturum açık kullanıcı her ekrandan çıkış yapabilir. Çıkıştan sonra oturum sunucuda geçersizdir; tarayıcı
   geri tuşu korumalı veriyi göstermez.
10. Kullanıcının kurumu yalnız oturumdan belirlenir. İstek gövdesinde ya da adreste gönderilen bir kurum
    kimliği yok sayılır. Oturumu olmayan istek organizasyona ait veriye erişemez.
11. Oturum açık her ekranda kullanıcı adı ve rolü görünür; kullanıcı menüsü kurumun adını, kullanıcının
    e-postasını ve "Çıkış yap" eylemini gösterir.
12. Kayıt, giriş ve çıkış gibi durum değiştiren istekler siteler arası istek sahteciliğine (CSRF) karşı
    korunur; geçerli koruma belirteci olmayan istek reddedilir.
13. Loglarda parola hiç, e-posta yalnız maskeli yer alır (ilk harf, `***`, alan adı: `a***@alanadi.com`). Başarısız giriş ve hesap kapanması kişisel veri
    yazmadan loglanır.

## User experience
- Flow:
  1. Girişsiz kullanıcı uygulamanın herhangi bir sayfasını açar → giriş sayfasına gider.
  2. Giriş sayfasındaki "Kaydolun" bağlantısı → kayıt sayfası → form doldurulur → "Kaydol ve karneye geç"
     → oturum açık olarak karne.
  3. Giriş sayfası → e-posta + parola → "Giriş yap" → karne (ya da süresi dolmuş oturumdan gelindiyse
     açılmak istenen sayfa).
  4. Kabukta kullanıcı çipi → kullanıcı menüsü → "Çıkış yap" → giriş sayfası.
- States (mockup artboard'larıyla aynı numaralar):
  - **S-1 Kayıt formu** — boş form, varsayılan ayarlar bilgisi, giriş bağlantısı.
  - **S-2 Kayıt — alan hataları** — hatalı her alanın altında mesaj, alan kırmızı çerçeveli; odak ilk hatalı alana gider.
  - **S-3 Kayıt tamamlanamadı** — "Kayıt tamamlanamadı. Bu e-postayla bir hesabınız varsa giriş yapın." (giriş bağlantılı).
  - **S-4 Gönderiliyor** — kayıt ve girişte düğme pasif ("Kaydediliyor…" / "Giriş yapılıyor…"), alanlar salt okunur; ikinci gönderim olmaz.
  - **S-5 Giriş formu** — e-posta, parola, "Giriş yap", kayıt bağlantısı.
  - **S-6 Giriş hatalı** — "E-posta veya parola hatalı. Bilgilerinizi kontrol edip yeniden deneyin."; parola alanı boşaltılır, e-posta kalır.
  - **S-7 Çok fazla deneme** — "Çok fazla deneme. 15 dakika sonra tekrar deneyin." İstemci adresi sınırı aşıldığında aynı kutu "Çok fazla istek. Biraz sonra tekrar deneyin." der.
  - **S-8 Oturum sona erdi** — giriş sayfasında bilgi kutusu: "Oturumunuz sona erdi. Yeniden giriş yapınca kaldığınız sayfaya dönersiniz."
  - **S-9 Sunucuya ulaşılamıyor** — kayıt ya da giriş isteği yanıtsız kalırsa (ağ hatası, 5 sn zaman aşımı, beklenmeyen yanıt) hata kutusu; girilen bilgiler (parola hariç) korunur.
  - **S-10 Giriş sonrası kabuk** — üst çubukta "Ad Soyad (Rol)" kullanıcı çipi; menüde kurum adı, e-posta, "Çıkış yap".
- Design reference: Claude artifact "Şirket Karnesi — Spec 0002 Kayıt ve giriş mockup",
  https://claude.ai/artifact/5LRkeWoQhZMYCSWp3hCH78 — **version `1797074238-86a9`** (ADR-0001).
  Görsel dil: "Şirket Karnesi" design system (https://claude.ai/artifact/PKcaF6nX8QF2E4v8peR8re, version
  `1796557527-8d4f`); giriş ekranları navigasyonsuz düz `ground` sayfasıdır (AppShell README).
- Accessibility:
  - Her alanın görünür `<label>`'ı var; hata ve yardım metni alana bağlı (`aria-describedby`), hatalı alan `aria-invalid`.
  - Hata kutuları `role="alert"`, bilgi kutusu `role="status"`.
  - Formlar yalnız klavyeyle doldurulup gönderilebilir; Enter gönderir.
  - Tarayıcı parola yöneticisi çalışır (`autocomplete`: username, current-password, new-password).
  - Metin kontrastı WCAG AA (4.5:1), kontrol kenarlıkları 3:1; otomatik erişilebilirlik denetiminde ihlal yok.
  - Giriş ve kayıt sayfaları 375 px genişlikte yatay kaydırmasız kullanılabilir.

## Constraints & out of scope
- Sensitive area: Kimlik doğrulama
- Sensitive area: Kiracı izolasyonu
- Sensitive area: Kişisel veri (KVKK)
- Split: proposed 0002 Kayıt ve giriş + 0003 Kullanıcılar ve roller (davet, rol atama, yetki matrisi) — accepted, Engin Demirog, 2026-12-12.
- Kriter sayısı (16) ~10 sınırının üstünde: kayıt ve giriş tek bir yetenektir (sisteme girmek) ve kriterlerin çoğu güvenlik sınırıdır; daha fazla bölünmez — Engin Demirog, 2026-12-12.
- Rol politikaları: bu spec yalnız Sahip rolünü atar. Rol bazlı yetki matrisi (`docs/security.md`) spec 0003'te uygulanır; o zamana dek oturum açık her kullanıcı Sahip'tir.
- Performans: giriş ve kayıt yanıtı (sızdırılmış parola kontrolü dahil) normal koşulda 2 sn'nin altında.
- Out of scope (v1 bu spec'te değil):
  - Ekip daveti, rol atama/değiştirme, kullanıcı çıkarma — spec 0003.
  - Google/Microsoft ile giriş (OIDC), SSO.
  - E-posta doğrulama ve "şifremi unuttum" — e-posta altyapısı 0003 ile gelir, ardından ayrı spec.
  - Kurum ayarlarını (para birimi, mali yıl, saat dilimi) değiştirme — Ayarlar spec'i.
  - Bir e-postanın birden fazla kuruma üyeliği, kurum seçimi.
  - "Beni hatırla", iki adımlı doğrulama.
  - Organizasyon verisinin dışa aktarımı ve silinmesi (B-7).
  - KVKK aydınlatma metni ve kayıt formundaki bağlantısı (B-14, pilottan önce zorunlu).

## Acceptance criteria
- [x] AC-1 — Geçerli bilgilerle kayıt: kurum ve Sahip rolündeki kullanıcı oluşur, kullanıcı oturum açık olarak karneye gelir; üst çubukta "Ad Soyad (Sahip)" görünür.
- [x] AC-2 — Yeni kurumun ayarları Türk lirası, Ocak, Europe/Istanbul'dur; karne başlığındaki çeyrek bu saat dilimine göre hesaplanır.
- [x] AC-3 — Kayıt doğrulama sınırları: boş ya da yalnız boşluk alan, 101 karakterlik kurum adı/ad soyad, 255 karakterlik ya da biçimsiz e-posta, 11 ve 129 karakterlik parola reddedilir ve alanın altında mesaj gösterilir; 100/254/12/128 karakter sınırları kabul edilir; reddedilen kayıtta veri oluşmaz (S-2).
- [x] AC-4 — Sızdırılmış parola listesinde geçen bir parola, uzunluğu geçerli olsa da kayıtta reddedilir.
- [x] AC-5 — Kayıtlı bir e-postayla (farklı harf büyüklüğüyle de) yeniden kayıt yeni kurum açmaz; S-3 mesajı gösterilir ve yanıt, e-postanın kayıtlı olduğunu ayırt ettirmez; aynı e-postayla eş zamanlı iki kayıttan yalnız biri başarılı olur, diğeri S-3'ü görür.
- [x] AC-6 — Doğru e-posta ve parolayla giriş yapılır, kullanıcı karneye gelir; oturum çerezi HttpOnly, Secure ve SameSite=Lax'tır; oturumu açık kullanıcı giriş ya da kayıt sayfasını açınca karneye yönlenir.
- [x] AC-7 — Hatalı parola ile kayıtlı olmayan e-posta aynı mesajı (S-6) ve aynı HTTP yanıtını alır; parola alanı boşaltılır.
- [x] AC-8 — Aynı e-postayla 5. başarısız denemeden sonra giriş 15 dakika kapanır (S-7): bu sürede doğru parola da reddedilir, 15 dakika sonra kabul edilir; 4 başarısız denemeden sonra başarılı giriş sayacı sıfırlar; kayıtlı olmayan e-posta aynı kapanmayı ve mesajı görür; aynı istemci adresinden dakikada 21. giriş ya da kayıt isteği reddedilir ve "Çok fazla istek. Biraz sonra tekrar deneyin." gösterilir.
- [x] AC-9 — 8 saat hareketsiz kalan oturumla yapılan istek oturum dışı sayılır; arada kullanılan oturum sürer, ancak en fazla 7 gün. Süresi dolmuş oturumla açılan sayfa giriş sayfasına S-8 mesajıyla yönlenir ve girişten sonra o sayfaya döner; uygulama dışı bir dönüş adresi yok sayılıp karneye gidilir.
- [x] AC-10 — Çıkıştan sonra eski oturum çereziyle yapılan istek 401 alır; kabuk giriş sayfasına döner.
- [x] AC-11 — İki ayrı kurumun kullanıcıları yalnız kendi kurumlarının verisini görür; istek gövdesinde ya da adreste başka bir kurumun kimliğini göndermek sonucu değiştirmez; oturumsuz istek 401 alır.
- [x] AC-12 — Kayıt, giriş ve çıkış istekleri geçerli CSRF belirteci olmadan 4xx ile reddedilir ve hiçbir durum değişmez.
- [x] AC-13 — Gönderim sürerken düğme pasiftir ve ikinci gönderim yapılmaz (S-4); istek ağ hatası, 5 sn zaman aşımı ya da beklenmeyen yanıtla biterse S-9 gösterilir ve parola dışındaki alanlar korunur.
- [x] AC-14 — Kullanıcı menüsü kurum adını, e-postayı ve "Çıkış yap"ı gösterir (S-10).
- [x] AC-15 — Erişilebilirlik: alanlar etiketli, hatalar alana bağlı ve ilk hatalı alana odaklanılır; formlar yalnız klavyeyle tamamlanır; hata kutuları `alert`, bilgi kutusu `status` rolündedir; otomatik a11y denetiminde (kontrast dahil) ihlal yoktur; sayfalar 375 px'te yatay kaydırmasızdır.
- [x] AC-16 — Loglarda parola hiç geçmez, e-posta yalnız `a***@alanadi.com` biçiminde maskeli geçer; başarısız giriş ve kapanma olayları kişisel veri olmadan loglanır.

## Definition of Done
- [x] Every acceptance criterion mapped to proof (test or reproducible observation)
- [x] `scripts/check` green
- [x] Independent review done; real findings fixed, noise rejected with written rationale, deferred ones in `specs/backlog.md`
- [x] Docs / ADRs updated if behavior or architecture changed
- [x] Spec moved to `specs/done/` (it becomes immutable there)

## Scorecard (fill at ship — honest numbers make the process improvable)
| Metric | Value |
|---|---|
| Spec revisions | 0 (onaydan sonra içerik değişmedi; yalnız Status → In progress) |
| Fix rounds | 3 (fix-1 review, fix-2 VERIFY, fix-3 review — yalnız doküman) · 3 review + 2 VERIFY turu |
| Review findings: real / noise / deferred | 11 / 4 / 8 (B-15…B-19, B-13 ve B-19 ekleri; VERIFY bulguları dahil) |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 (henüz üretimde değil) |
