# Spec 0004 — Token tasarrufu (kaliteyi koruyarak)

- Status: Shipped
- Mode: lite
- Plan: `specs/plans/0004-plan.md`
- Self-critique: done

## Intent
Proje sahibi, ajanla geliştirmenin token maliyetini düşürmek istiyor; kalite kapılarından hiçbiri
gevşemeyecek. Spec 0002'nin son turunda bağımsız VERIFY yaklaşık 276 bin, inceleme yaklaşık 77 bin token
harcadı; önceki VERIFY'ın kırma kayıtları dosyada olmadığı için 16 kriterin tamamı yeniden kırıldı. Başarı:
kanıtlanmış ve değişmemiş bir iş ikinci kez yapılmaz, her adım gerektirdiği güçte modelle çalışır ve harcama
her spec'te ölçülür. Bilerek yapılmayanlar: inceleme, kırma testi, kriter ya da insan kapısı azaltmak.

## Requirements
1. **VERIFY kaydı.** Her VERIFY turunun sonucu spec'in planında kalır: turun baktığı commit ve her kriter için
   kanıtlayan test ya da gözlem, yapılan kırma, kırmızı sonuç, durum. Kaydı bağımsız QA üretir; plana değiştirilmeden
   aktarılır. Çıktı dökümü ve ekran görüntüsü repoya girmez.
2. **Yeniden VERIFY kapsamı.** Kaydı olan bir spec'te sonraki tur yalnız şu kriterleri yeniden kanıtlar:
   - kaydından beri üretim kodu, testi ya da spec/plan metni değişenler;
   - ortak koddan, yapılandırmadan, bağımlılıktan ya da derleme/CI ayarından etkilenebilecek olanlar;
   - önceki turda PASS olmayan ya da kaydı eksik olanlar.
   Kalan kriterler önceki kayda commit'iyle atıf yapar. Etkilenip etkilenmediği belirsiz kriter etkilenmiş sayılır.
   Kapsamı builder değil QA belirler ve her atıf için nedenini yazar.
3. **Değişmeyen güvence.** Kapsam daralsa da tam kontrol, bakılan commit için yeşil olmalıdır; hassas alandaki her
   kriterin kayıtta bir kırması bulunur; ilk VERIFY her zaman bütün kriterleri kapsar.
4. **Model ve efor.** Her iş türü için önerilen model gücü ve efor tek bir yerde yazılıdır; hassas alan için ayrı,
   daha yüksek bir taban vardır. Zincir, bağımsız inceleme ve VERIFY'ı bu tabloya göre başlatır. İnsanın o iş için
   verdiği talimat tablodan önce gelir. Seçilen model yoksa daha zayıfına sessizce geçilmez, insana sorulur.
5. **Yükseltme.** Tablodaki düzey yetmezse önce efor, sonra model yükseltilir. Daha ucuz modelle yapılan bir iş
   incelemede Medium veya üstü gerçek bulgu alırsa düzeltmesi ve o spec'teki aynı tür işler bir üst modelle yapılır.
6. **Çıktı okuma.** Uzun komut çıktısında önce sonuç ve hata satırları okunur; karar ayrıntıya bağlıysa ayrıntı
   tam okunur. Kırmızı bir sonuç süzülerek yeşil gösterilemez; boş kalan süzme kanıt sayılmaz.
7. **Ölçüm.** Spec karnesinde bağımsız adımların (plan kontrolü, inceleme, VERIFY) token toplamı tur tur yer alır.
   Araç sayı vermiyorsa "ölçülmedi" yazılır; tahmin yazılmaz.

## User experience
none — no user interface (ADR-0001 mockup'ı yalnız arayüzlü spec'ler için ister).

## Constraints & out of scope
- `AGENTS.md` değişmez kuralları ve insan kapıları aynen kalır; hiçbir test, kontrol adımı ya da inceleme turu kalkmaz.
- Kurallar araçtan bağımsız yazılır; Claude'a özgü model adları ayrı ve kolay güncellenir durur.
- Ürün kodu ve davranışı değişmez.
- Sayısal tasarruf sözü verilmez: karşılaştırma noktası spec 0002'dir, sonuç ilk olarak spec 0003'te ölçülür.
- Hassas alan yok: değişen yalnız geliştirme süreci.
- Out of scope: oturum başına bütçe ya da otomatik durdurma, kullanıcı hesabındaki bağlayıcı ayarları,
  `scripts/check`'in hızlandırılması, eski spec ve planlara geriye dönük kayıt eklemek.

## Acceptance criteria
- [x] AC-1 — Plan şablonunda VERIFY kaydının yeri ve biçimi tanımlıdır; commit, kriter, kanıt, kırma, kırmızı sonuç ve durum alanlarını içerir (Gereksinim 1).
- [x] AC-2 — VERIFY yönergesi ilk turda bütün kriterleri, sonraki turda yalnız Gereksinim 2'deki kriterleri ister; belirsiz olanı etkilenmiş sayar ve her atıf için neden ister.
- [x] AC-3 — Yalnız yönergeyi okuyan bağımsız bir okuyucu şu üç durumda doğru kapsamı çıkarır: yalnız doküman değişikliği (`efe7191..a480bd8`) → hiçbir kriter yeniden kırılmaz; fix-2 (`212c27b..1a201ea`) → en az AC-9 yeniden kanıtlanır, AC-4 atıfla geçer; kaydı olmayan spec → bütün kriterler.
- [x] AC-4 — Yönerge, daraltılmış turda da bakılan commit için tam yeşil kontrolü ve hassas alanda kriter başına bir kayıtlı kırmayı zorunlu tutar.
- [x] AC-5 — Model ve efor tablosu tek yerdedir; spec, plan, kodlama, inceleme, VERIFY ve mekanik işleri kapsar; hassas alan tabanını, yükseltme kuralını, insan talimatının önceliğini ve model bulunamazsa sormayı içerir.
- [x] AC-6 — Zincir ve inceleme/VERIFY komutları, desteklenen bütün araç uyarlamalarında bu tabloya yönlendirir; uyarlamalar birbiriyle uyumludur.
- [x] AC-7 — Çıktı okuma kuralı yazılıdır; kırmızı sonucun gizlenemeyeceğini ve boş süzmenin kanıt olmadığını söyler.
- [x] AC-8 — Spec şablonlarının karnesinde bağımsız adımların token satırı vardır; sayı yoksa "ölçülmedi" yazılır.
- [x] AC-9 — Korunan davranış: `AGENTS.md` değişmez kuralları, insan kapıları ve `scripts/check.conf` adımları değişmez; süreç betiklerinin kendi testi ve `doctor --strict` hatasız geçer.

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
| Fix rounds | 2 (fix-1 review — yalnız doküman, fix-2 VERIFY — yalnız kanıt) · 2 plan kontrolü + 3 review + 2 VERIFY turu |
| Review findings: real / noise / deferred | 6 / 0 / 2 (B-20, B-21; VERIFY dahil) · plan kontrolü ayrıca: 8 / 0 / 0 |
| Regressions introduced | 0 |
| Bugs escaped to production | 0 (süreç değişikliği) |
| Independent-step tokens (plan check / review / VERIFY, per round; "ölçülmedi" when the tool gives no number, never an estimate) | plan check: tur 1 68.611 · tur 2 73.697 (aynı oturum sürdürüldü, aracın bildirdiği sayı) · AC-3 denemesi: tur 1 68.770 · tur 2 72.462 (aynı oturum sürdürüldü) · tur 3 87.498 · review: tur 1 79.707 · tur 2 86.455 (aynı oturum sürdürüldü) · VERIFY: tur 1 84.599 · tur 2 109.847 (review tur 3 ile tek geçiş). Sürdürülen oturumlarda sayı aracın bildirdiği oturum sayacıdır |
