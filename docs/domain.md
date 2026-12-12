# Domain

> Bootstrap 2026-12-12'de `docs/brief/sirket-karnesi-domain-brief.pdf` (v1.0) ve görüşmeden dolduruldu.
> Bu dosyada olmayan bir terim için ajan kendi anlamını uydurur — önce buraya ekleyin.

**Ürün:** Şirket Karnesi — 5–100 kişilik KOBİ'ler için çok kiracılı, sektör bağımsız yönetim
karnesi: teklif → iş → gelir planı → tahsilat → hedef zinciri tek yerde. CRM değildir (iletişim
geçmişi, aktivite, pazarlama yok); muhasebe programı değildir (fatura, KDV, resmi defter yok).
**Kurucu ilke:** hedef gerçekleşmesi elle girilmez, zincirden akar. Kullanıcıya çift veri girişi
yaptıran her tasarım reddedilir.

**Personalar:** Şirket Sahibi/GM (karneyi okur, hedef koyar) · Satış Sorumlusu (teklif hattı) ·
Finans/Operasyon (gelir planı, tahsilat, gider) · Görüntüleyici (salt okur).

## Ubiquitous language

Kod tanımlayıcıları İngilizce (sağdaki karşılık), ekran metni ve dokümanlar Türkçe.

| Term | Meaning | Notes / not to be confused with |
|---|---|---|
| Organizasyon (`Organization`) | Kiracı: tek para birimi, mali yıl başlangıcı, gider kategorileri | Verisi diğer organizasyonlardan tamamen izoledir |
| Kullanıcı (`User`) | Bir organizasyonun üyesi; rolü sahip / satış / finans / görüntüleyici | Rol tek ve organizasyon başınadır |
| Müşteri (`Customer`) | Hafif kart: unvan, iletişim, etiketler; teklif ve işlerin çapası | CRM kaydı değildir — iletişim geçmişi yok |
| Teklif (`Quote`) | `TKF-YYYY-NNN` kimlikli, sürümlü satış teklifi | Revizyon ayrı teklif değildir |
| Revizyon (`QuoteRevision`) | Teklifin bir sürümü (R0, R1, …): tutar, kapsam notu, tarih | Yalnız eklenir; son sürüm geçerlidir |
| Teklif Hattı (`Pipeline`) | Açık (sonuçlanmamış) tekliflerin toplamı ve listesi | "Açık" = TASLAK, GÖNDERİLDİ, REVİZYONDA |
| Kazanma oranı (`WinRate`) | Kazanılan / (kazanılan + kaybedilen) teklif, adet ve tutar bazında | VAZGEÇİLDİ paydaya girmez |
| İş (`Job`) | Sözleşme; kazanılan tekliften ya da doğrudan açılır, `İŞ-NNN` | Teklif değildir; tutarı sözleşme tutarıdır |
| Dağıtım şablonu (`AllocationTemplate`) | Sözleşme tutarını aylara bölme kuralı: tek seferlik / N eşit taksit / aylık tekrarlı (bitişli, süresiz) / elle | |
| Gelir Planı Satırı (`RevenueLine`) | Bir işin bir aya (dönem) düşen planlanan tutarı; BEKLİYOR veya TAHSİL EDİLDİ | GECİKTİ bir durum değil, hesaplanır (BR-9) |
| Tahsilat (`Collection`) | Satırın TAHSİL EDİLDİ işaretlenmesi: tarih + isteğe bağlı not | Fatura değildir |
| Geciken tahsilat (`Overdue`) | BEKLİYOR ve vadesi geçmiş satır | |
| Gider (`Expense`) | Tarih, kurum tanımlı kategori, tutar, açıklama; tekrarlı olabilir | |
| Dönem (`Period`) | Takvim ayı, `YYYY-MM` | Mali yıl başlangıcı çeyrek/yıl sınırını belirler |
| Hedef (`Target`) | Dönem (ay) × metrik tutarı; v1 metriği: tahsil edilen gelir | Çeyrek/yıl hedefi roll-up'tır |
| Gerçekleşme (`Actual`) | Bir dönemde tahsil edilen gelir toplamı (nakit esası) | Elle girilmez |
| Karne (`Scorecard`) | Hesaplanan görünüm: hedef vs gerçekleşme, açık hat, gelir−gider, geciken tahsilat, 3 ay projeksiyon | Varlık değildir, saklanmaz |
| Projeksiyon | Gelecek ayların planlı satırları + tekrarlı gider önerileri | Senaryo (v3) değildir |
| Olay kaydı (`EventLog`) | Durum geçişi, revizyon, hedef değişikliği, satır bölme…: varlık, olay, aktör, zaman | Yalnız eklenir |

## Business rules

- **BR-1:** Teklif kimliği `TKF-YYYY-NNN`; NNN organizasyon içinde her yıl 001'den başlar. İş kimliği `İŞ-NNN`, organizasyon içinde tekil.
- **BR-2:** Teklif durumları: TASLAK → GÖNDERİLDİ ⇄ REVİZYONDA → KAZANILDI | KAYBEDİLDİ | VAZGEÇİLDİ. Son üç durum kesindir; çıkış yoktur.
- **BR-3:** Revizyonlar yalnız eklenir (R0, R1, …); eski sürüm silinmez, değiştirilmez. Teklifin geçerli tutarı son sürümün tutarıdır.
- **BR-4:** KAYBEDİLDİ geçişi neden kodu ister: fiyat / rakip / zamanlama / diğer.
- **BR-5:** KAZANILDI geçişi aynı işlemde İş açar; sözleşme tutarı son revizyonun tutarıdır. Bir tekliften en fazla bir İş açılır.
- **BR-6:** İş teklifsiz de açılabilir (doğrudan sözleşme).
- **BR-7:** İş durumları: AKTİF → TAMAMLANDI | İPTAL.
- **BR-8:** Bitişi belli bir işin gelir planı satırlarının toplamı her zaman sözleşme tutarına eşittir (elle düzenlemede de). Süresiz aylık sözleşmede sözleşme tutarı aylık tutardır ve satırlar her zaman 12 ay ileriye kadar üretilir.
- **BR-9:** GECİKTİ saklanmaz: BEKLİYOR satırın vadesi (dönemin son günü) organizasyonun "bugün"ünden önceyse GECİKTİ'dir.
- **BR-10:** Gerçekleşme yalnız tahsil edilmiş satırlardan oluşur (nakit esası) ve **tahsilat tarihinin ayına** yazılır (satırın dönemine değil). Elle gerçekleşme girişi yoktur.
- **BR-11:** Çeyrek ve yıl hedefi aylık hedeflerin toplamıdır. Çeyrek hedefi elle de girilebilir; ay toplamıyla farkı uyarıyla gösterilir.
- **BR-12:** Hedef değişikliği tarihçelidir: kim, ne zaman, eski değer. Üzerine yazılmaz.
- **BR-13:** Tekrarlı gider gelecek aylara projeksiyon üretir; gerçek kayda dönüşmesi tek tıkla onay ister.
- **BR-14:** Tutarlar KDV hariçtir; organizasyon başına tek para birimi; gösterim varsayılan kuruşsuz.
- **BR-15:** Görüntüleyici rolü hiçbir şeyi değiştiremez.
- **BR-16:** Kısmi tahsilatta satır ikiye bölünür: tahsil edilen kısım TAHSİL EDİLDİ, kalan aynı dönemde BEKLİYOR. Bölme olay kaydına yazılır.
- **BR-17:** Geçmiş aylar kilitlenmez (v1); her düzeltme olay kaydına yazılır.

## Key domain invariants

1. Gerçekleşme elle girilmez; yalnız tahsilattan türetilir.
2. Revizyonlar ve olay kaydı yalnız eklenir — değiştirilmez, silinmez.
3. Organizasyonlar arası tam veri izolasyonu: hiçbir sorgu, yanıt, log veya e-posta başka bir organizasyonun verisini taşımaz.
4. Bitişi belli bir işin satır toplamı = sözleşme tutarı (BR-8).
5. Karne toplamları ayrı tabloda saklanmaz; her seferinde hesaplanır.

## Sensitive areas

Bir spec bunlardan birine dokunuyorsa Constraints'te `Sensitive area: <ad>` yazar.

- **Kiracı izolasyonu** — organizasyon kimliği, global sorgu filtresi, organizasyona ait her uç nokta.
- **Kimlik doğrulama** — parola saklama, Google/Microsoft OIDC, oturum ve cookie.
- **Yetkilendirme** — rol politikaları, görüntüleyicinin salt okurluğu (BR-15).
- **Para ve hedef hesapları** — dağıtım ve yuvarlama, tahsilat, gerçekleşme, roll-up, karne sayıları.
- **Excel içe aktarımı** — güvenilmeyen dosya, toplu yazma.
- **Kişisel veri (KVKK)** — kullanıcı e-postaları, müşteri iletişim bilgileri; loglar ve e-posta özeti.
