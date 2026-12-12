# ADR 0001 — Ekranı olan her spec, brief'in görsel diline uygun, sürümü sabitlenmiş bir mockup taşır

- Status: Accepted
- Date: 2026-12-12

## Context
Şirket Karnesi'nin bilgi mimarisi ve görsel dili domain brief'inde (`docs/brief/sirket-karnesi-domain-brief.pdf`,
§5 Ekranlar) üç mockup ile tanımlı: koyu lacivert sol menü, mavi vurgu, kart düzeni, ₺ tutarlar,
durum rozetleri. Brief "bilgi mimarisi korunmalıdır" diyor. Spec şablonu "User experience →
Design reference" alanında sabit bir tasarım sürümü istiyor; tasarım yoksa ajan görsel uyduramaz
(`prompts/spec.md`). Ürün sahibi ilk özellikte (2026-12-12) her özelliğin bir mockup ile
ilişkilendirilmesini ve mockup'ların Claude artifact olarak gösterilmesini istedi.
Karar spec 0001 netleştirme kapısında ürün sahibi tarafından kabul edildi.

## Decision
Ekranı olan her spec (feature ve CHANGE mini-spec), ANALYZE sırasında brief'in görsel diline uygun
bir Claude artifact mockup'ı ile birlikte yazılır; spec'in "Design reference" alanı mockup'ın
linkini ve **sürüm kimliğini** taşır ve spec onayı o sürümü onaylar. Mockup'ta spec'in
"States" listesindeki her durum ayrı bir artboard'dur (S-1…S-n).

## Consequences
- Her ekran kararı kodlanmadan önce görünür ve onaylanır; VERIFY ekran görüntüleri sabit bir
  sürümle karşılaştırılır (`docs/testing.md`, Evidence for UI criteria).
- Mockup repoya kopyalanmaz (Evidence policy); yalnız link + sürüm spec'te durur.
- Onaydan sonra mockup değişikliği spec değişikliğidir (R-08).
- Maliyet: her UI spec'inde ANALYZE uzar; artifact'e erişim claude.ai hesabı ister.
- Ekranı olmayan spec'ler ("none — no user interface") mockup taşımaz.

## Alternatives considered
- **Mockup yok, brief'teki görsellere atıf:** brief yalnız üç ekranı gösteriyor; durumlar (boş,
  yükleniyor, hata, yetki yok) ve diğer ekranlar tanımsız kalır — ajan görsel uydurur.
- **Figma vb. harici tasarım aracı:** ekipte tasarımcı ve araç yok; ek lisans ve el değiştirme maliyeti.
- **Mockup'ı repoda HTML olarak tutmak:** Evidence policy'ye aykırı (tasarım kopyası repoda
  durmaz) ve sürüm onayı izlenemez.

## Revisit triggers
- Ekibe tasarımcı katılır ve ayrı bir tasarım aracı benimsenir.
- Bir tasarım sistemi (design system) kurulur — mockup'lar ondan üretilmeli.
- Mockup üretimi ANALYZE süresini belirgin biçimde uzatır ya da onaylanan mockup ile çıktı sık sapar.
