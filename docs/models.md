# Models & effort

> Hangi iş hangi güçte modelle ve hangi eforla yapılır (spec 0004). Amaç: her adıma gerektirdiği kadar
> güç, hassas alanda daha yüksek taban. Bağımsız bir adımı başlatan bu tabloyu uygular.

| İş | Hassas alan (taban) | Diğer |
|---|---|---|
| Spec ve netleştirme | varsayılan · medium | varsayılan · medium |
| Plan ve plan kontrolü | güçlü · high | varsayılan · medium |
| Kodlama | varsayılan · high | ekonomik · medium |
| İlk inceleme | güçlü · high | varsayılan · medium |
| Düzeltme sonrası dar inceleme | varsayılan · medium | varsayılan · medium |
| VERIFY | varsayılan · high | varsayılan · high |
| Doküman, ekran görüntüsü, küçük CI işi | ekonomik · medium | ekonomik · medium |
| Log süzme, dosya bulma (karar vermez) | hafif · low | hafif · low |

"Hassas alan" `docs/domain.md`'deki listedir. Tek geçişli inceleme (REVIEW + VERIFY) iki satırdan yüksek olanı alır.

## Rules
1. **İnsanın o iş için verdiği talimat tablodan önce gelir.**
2. **Ana oturumun modelini insan seçer;** ajan onu değiştirmez, farklı düzeyi alt ajanda ya da yeni oturumda kullanır.
   Alt ajan ana oturumdan daha güçlü bir modelle yalnız bu tablo ya da insan istediğinde başlatılır.
3. **Model yoksa sor.** Tablodaki düzey kullanılamıyorsa daha zayıfına sessizce geçilmez; insana sorulur.
4. **Yükseltme:** düzey yetmezse önce efor bir basamak artar (medium → high), sonra model (varsayılan → güçlü).
   `xhigh` ve `max` yalnız insan isterse.
5. **Ekonomik modelle yapılan iş** incelemede Medium veya üstü gerçek (`real`) bulgu alırsa düzeltmesi ve o
   spec'teki aynı tür kalan işler varsayılan modelle yapılır.

## Levels → models
Yalnız bu tablo model adı taşır; yeni model çıkınca yalnız burası değişir (son gözden geçirme: 2026-12-27).

| Düzey | Claude | Başka araçlar |
|---|---|---|
| güçlü | Fable 5.2 | aracın en güçlü muhakeme modeli |
| varsayılan | Opus 5.6 | aracın ana kodlama modeli |
| ekonomik | Sonnet 5.6 | bir alt model |
| hafif | Haiku 5.5 | en hızlı, en ucuz model |
