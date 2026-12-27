# Security

> Bootstrap 2026-12-12'de görüşmeden dolduruldu. Ajanlar her plan ve incelemede bu kurallara uyar.

## Secrets
- Secrets never enter the repo, specs, prompts, or chat. `.env` is gitignored; provide `.env.example`.
- Agents never print secret values, even when debugging.
- Geliştirme: `dotnet user-secrets` ve git dışı `.env.local`. Canlı: ortam değişkenleri / barındırma
  platformunun secret store'u. Testler yalnız sahte değer kullanır.
- OAuth client secret'ları ve veritabanı parolası hiçbir zaman loglanmaz.

## Input & output
- Her API girdisi sınırda doğrulanır (FluentValidation): tutar negatif olamaz, `Period` biçimi
  doğrulanır, metin alanlarının uzunluk sınırı vardır.
- **Excel içe aktarımı:** yalnız `.xlsx`, en fazla 5 MB; formüller çalıştırılmaz, yalnız hücre
  değeri okunur; dosyanın tamamı önce doğrulanır, sonra tek işlemde **ya hep ya hiç** yazılır;
  hatalı satırlar satır numarasıyla raporlanır.
- Excel'e dışa aktarım eklenirse `=`, `+`, `-`, `@` ile başlayan hücreler kaçışlanır (formül enjeksiyonu).
- Önyüzde `dangerouslySetInnerHTML` yasaktır.
- Hata yanıtları RFC 9457 ProblemDetails + sabit hata kodudur; SQL, yığın izi, başka bir
  organizasyonun varlığı ya da e-posta adresi asla sızmaz. Beklenmeyen hata: 500 + `traceId`.
- Loglar yapılandırılmıştır; e-posta maskelenir, müşteri iletişim bilgisi ve tutar loglanmaz.

## AuthN / AuthZ
- **Kimlik doğrulama:** ASP.NET Core Identity parola özetleyicisi (ADR-0002) — e-posta + parola (en az 12 karakter, sızmış parola
  kontrolü) ve Google/Microsoft OpenID Connect. Oturum cookie ile: `HttpOnly`, `Secure`,
  `SameSite=Lax` + CSRF koruması (önyüz ve API aynı alan adında; JWT yok). Başarısız girişlerde
  hız sınırı ve geçici hesap kilidi.
- **Varsayılan ret:** her uç nokta bir rol politikası taşır; politikasız uç nokta mimari testinde
  kırmızıdır. Rol kontrolü sunucudadır; önyüzdeki gizleme yalnız kullanım kolaylığıdır.
- **Kiracı:** organizasyon kimliği yalnız oturumdan okunur — istek gövdesinden veya URL'den asla.
  Global sorgu filtresi (F-4) her sorguda; başka organizasyonun kaydı 404 döner.
- **Yetki matrisi:**

| Rol | Yetki |
|---|---|
| Sahip | Her şey: hedefler, kullanıcılar, ayarlar dahil |
| Satış | Müşteri ve teklif (okuma: karne) |
| Finans | İş, gelir planı, tahsilat, gider, içe aktarım (okuma: karne) |
| Görüntüleyici | Yalnız okuma (BR-15) |

- **Kişisel veri (KVKK):** minimum veri; organizasyon verisinin dışa aktarımı ve silinmesi backlog'da (B-7).

## Dependencies
- Yeni NuGet/npm paketi PLAN'da gerekçesiyle önerilir; plan onayıyla onaylanır.
- Ölçüt: lisans MIT / Apache-2.0 / BSD / MPL; son 12 ayda bakım; bilinen High/Critical CVE yok.
- Sürümler sabitlenir: backend'de Central Package Management (`Directory.Packages.props`),
  önyüzde `package-lock.json`.
- `scripts/check` full profilinde zafiyet taraması: `dotnet list package --vulnerable
  --include-transitive` ve `npm audit --audit-level=high` (ağ gerektirir).

## Review lens
Security is a mandatory dimension of every independent review (see `prompts/review.md`), not a
separate afterthought phase.
Bu projede inceleme özellikle sorar: kiracı filtresi atlanmış mı (`IgnoreQueryFilters`, ham SQL)?
Rol politikası eksik mi? Para hesabında `double`/yuvarlama hatası var mı? Logda kişisel veri var mı?
