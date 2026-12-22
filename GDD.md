# Game Design Document (GDD) — *Sunum: 3D Tuzaklı Parkur & Performans Optimizasyon Demosu*

> [!NOTE]
> Bu doküman Unity `6.6` (`6000.6.12f1`) üzerinde geliştirilen `sunum` projesinin oyun tasarımını, engel/tuzak mekaniklerini ve performans optimizasyon (Culling & LOD) mimarisini akademik sunuma hazır formatta tanımlar.

---

## 1. Oyun Kimliği (Game Overview)

| Özellik | Değer |
| --- | --- |
| **Proje Adı** | Sunum — 3D Tuzaklı Parkur & Performans Optimizasyon Demosu |
| **Tür** | 3D Fizik Tabanlı Engel Parkuru (Obstacle Course / Arcade Dodge) |
| **Oyun Motoru** | Unity `6.6` (`6000.6.12f1`) |
| **Render Pipeline** | Universal Render Pipeline (`URP 17.6.0`, Forward+) |
| **Paketler** | Unity Input System (`1.20.1`), Cinemachine (`6.6.0`), uGUI (`2.6.0`) |
| **Platform** | PC (Windows Standalone / Unity Editor) |
| **Kontroller** | Klavye/Fare: `WASD` / Ok Tuşları (Kameraya Göre Hareket), **Sağ Tık Sürükle** (Kamera Döndürme), **Fare Tekerleği** (Zoom), `E` / `F` / `Enter` (Etkileşim), `R` (Yeniden Başlat), `Esc` (Çıkış) • Gamepad: Sol Analog (Hareket), Sağ Analog (Kamera), South/West (Etkileşim) |
| **Sunum / Debug Tuşları** | `F1` (Performans Paneli), `O` (Occlusion Culling Toggle), `L` (LOD Renk Modu), `B` (Düşük LOD Bias Toggle), `T` (Toon Dış Çizgi Toggle) |

### Yüksek Konsept (High Concept)
Oyuncunun dar koridorlar, zamanlı düşen bloklar, ölümcül dönen bariyerler/değirmen kanatları ve merak duygusunu cezalandıran etkileşimli bir tuzak sandığıyla dolu parkurda en az çarpmayla ve elenmeden yeşil bitiş alanına ulaşmaya çalıştığı; arka planda **4 katmanlı Culling** ve **3 seviyeli prosedürel LOD** mimarisiyle optimize edilmiş 3D aksiyon-parkur oyunu.

---

## 2. Temel Oynanış Döngüsü (Core Gameplay Loop)

```mermaid
flowchart LR
    A["Başlangıç (33.45, 0.46, 0.50)"] --> B["Koridor & Duvarlardan Kaçınma"]
    B --> C{"Yan Oda Kararı"}
    C -- "Sandığa Git [E]" --> D["Tuzak: 4 Küre ile Elenme"]
    C -- "Ana Yoldan Devam" --> E["Dönen Engellerden Geçiş"]
    E -- "Çarpışma" --> F["Elenme (ELENDİN!)"]
    E -- "Başarılı Geçiş" --> G["Bitiş Çizgisi (TEBRİKLER!)"]
    D --> H["R ile Anında Tekrar"]
    F --> H
    G --> H
    H --> A
```

- **Kazanma Koşulu:** Elenmeden yeşil bayraklı `Bitis_Cizgisi` (`(-10.00, 0.00, 152.00)`) alanına ulaşmak. Amaç parkuru en düşük **süre** ve en az **çarpma** sayısıyla tamamlamaktır.
- **Kaybetme (Elenme) Koşulları:**
  1. Sol yan odadaki **`Sandik_Tuzagi`** ile etkileşime geçip (`E`) yukarıdan inen 4 güdümlü topa yakalanmak.
  2. Parkurdaki dönen bariyer, çift pervane veya süpürücüye (`spinner`) çarpmak.
  3. Yeni etaplardaki kayan kırmızı bariyer veya kıskaç kapılarına (`MovingObstacle`) çarpmak.
  4. Yukarıdan gerçekçi büyüyen gölge iziyle düşen bloklara (`dropper`) yakalanmak.

---

## 3. Oyun Mekanikleri ve Tehlike Tasarımı

### 3.1 Oyuncu Karakteri, Hareket ve Fizik (`mover.cs`, `PlayerVisualController.cs`)
- **Görsel & Animasyon:** `Blink — FREE Low Poly Human` (`HumanMale_Character_FREE`, `Starter_Chest` / `Starter_Pants` / `Starter_Boots` kıyafetli) kök küpün yerini alır. `Assets/Generated/PlayerAnimator.controller` üzerinden `Idle`, `RunForward` ve `Death` humanoid animasyonları çalışır.
- `Rigidbody.linearVelocity` tabanlı, `FixedUpdate` içinde çalışan fiziksel hareket (`moveSpeed = 10`).
- `rb.sleepThreshold = 0f` ayarı ile oyuncu hareketsiz dursa bile dönen engellerin çarpışma tespiti kaçırılmaz.
- Etkileşim, bitiş veya elenme durumlarında `GameManager.Instance.IsMovementLocked` hareketi kilitler.
- Elenme anında oyuncu hızları sıfırlanarak `isKinematic = true` moduna alınır (PhysX uyarısı üretmeden dondurulur), `Death` animasyonu tetiklenir ve `MaterialPropertyBlock` ile kırmızı vurulma tonu uygulanır.

### 3.2 Kamera Sistemi (`CameraOrbitController.cs`)
- `CinemachineCamera` + `CinemachineFollow` (`FollowOffset: (0, 7, -10)`, `PositionDamping: (0.2, 0.2, 0.2)`) + `CinemachineHardLookAt`.
- **Sağ tık basılı sürükleyerek** kamera serbestçe döndürülür (`15°–70°` dikey sınır), **fare tekerleği** ile yakınlaşılır/uzaklaşılır (`7–22 m`); **Gamepad sağ analog** desteği mevcuttur.
- Oyuncu `WASD` hareketi ve karakter yönelimi kameranın baktığı yöne göre otomatik hesaplanır.
- `Main Camera` üzerinde `useOcclusionCulling = true` ve `CameraLayerCulling` bileşeni aktiftir.

### 3.3 Engel ve Tuzak Matrisi

| Engel / Sistem | Script | Davranış | Sonuç |
| --- | --- | --- | --- |
| **Statik Duvarlar & Bloklar** | `Assets/scripts/obejecthit.cs`, `Assets/scripts/scorer.cs` | Temas edilen duvar `cyan` rengine döner, `"hit"` etiketi alır. `HashSet<GameObject>` sayesinde her engel en fazla 1 kez sayılır (tag yarış durumu ve zemin sayma hatası giderildi). | Elenmez; **Çarpma +1** ceza puanı |
| **Kayan Bariyerler & Kıskaçlar (`_Yeni_Parkur`)** | `Assets/scripts/Sistemler/MovingObstacle.cs` | `Z = 69–81` arası 3 şaşırtmalı kayan bariyer ve `Z = 135–142` arası 2 senkron kıskaç çifti (`Mathf.Sin`). | **Anında Elenme (`ELENDİN!`)** |
| **Gölge İzli Düşen Bloklar** | `Assets/scripts/dropper.cs` | Oyuncu `13.5 m` yaklaştığında blok doğal rengiyle yukarıdan inmeye başlar; yerde yarı saydam koyu **gölge izi** (`_Golge`, Outline dışı) blok yaklaştıkça yükseklikle senkron büyüyüp koyulaşır. | **Anında Elenme (`ELENDİN!`)** |
| **Tuzaklı Hazine Sandığı (`Sandik_Tuzagi`)** | `Assets/scripts/Sistemler/ChestTrap.cs`, `Assets/scripts/triggerproje.cs`, `Assets/scripts/flyatplayer.cs` | Sol odada (`(2.27, 0.00, 0.85)`) sıcak Point Light ile oyuncuyu çeker. `3.6 m` mesafede `[E] Sandığı Aç` çıkar; etkileşimde oyuncu kilitlenir, menteşeli kapak (`KapakPivot`) `+75°` açılır ve `0.1 sn` sonra yukarıdaki (`y ≈ 13–14 m`) 4 ateş rengi küre (`speed = 30`) oyuncuyu takip ederek vurur. | **Anında Elenme (`ELENDİN!`)** |
| **Dönen Bariyer & Değirmen (`dönen şey`)** | `Assets/scripts/spinner.cs` | Kare hızından bağımsız dönüş (`Time.deltaTime * 60f`). Alçak yatay bariyer (`Z = 28.4`, `yAngle = 1.25`) ve 4 kanatlı dikey değirmen (`Z = 50.6`, `zAngle = 1.1`). `CullingGroup` tarafından görünürlük bazlı yönetilir. | **Anında Elenme (`ELENDİN!`)** |

---

## 4. Bölüm Tasarımı (Level Design & Parkur Akışı)

1. **Bölge 1 — Başlangıç & Kıvrımlı Sağ Koridor:** Oyuncu `(33.45, 0.46, 0.50)` konumunda başlar; açılı duvarlar oyuncuyu sola ve içeri yönlendirerek temel kontrol ısınmasını sağlar.
2. **Bölge 2 — Üst Geçit & Gecikmeli Düşen Tuzak:** `(1.84, 8.98, 9.61)` konumundaki `düşen nesne`, 2 saniye sonunda aşağı düşerek zamanlama baskısı yaratır.
3. **Bölge 3 — Sol Yan Oda ("Merak Tuzağı"):** Parkurun solunda şaşırtma duvarlı (`wall (8)`) kapalı oda. İçerideki ahşap/altın/yakut detaylı **`Sandik_Tuzagi`** ödül vaadiyle oyuncuyu çeker; açmaya çalışan oyuncu kaçamadan yukarıdan inen 4 kırmızı-turuncu topla elenir (Risk / Keşif tuzağı).
4. **Bölge 4 — İlk Dönen Engel Koridoru:** Alçak yatay dönen bariyer (`Z = 28.4`) ve yüksekte 4 kanatlı dikey değirmen (`Z = 50.6`).
5. **Bölge 5 — Genişletilmiş Parkur (`_Yeni_Parkur`, `Z = 62.5 .. 158.5`, `ground`: `200 m × 302 m`):**
   - **Etap A — Kayan Bariyer Geçidi (`Z = 69, 75, 81`):** 3 adet ölümcül kayan kırmızı bariyer (`Kayan_Engel_1..3`).
   - **Etap B — Dar Slalom & Sürpriz Düşen Bloklar (`Z = 89 .. 103`):** 3 statik slalom duvarı + oyuncu yaklaşınca düşen 2 mor blok (`Dusen_Tuzak_1/2`).
   - **Etap C — Çift Dönen Pervane & Süpürücü (`Z = 117, 125`):** Ters yönlü 2 pervane (`Donen_Pervane_Sol/Sag`) ve geniş süpürücü (`Donen_Supurucu`).
   - **Etap D — Son Kıskaç Kapıları & Bitiş (`Z = 135, 142` → `152`):** 2 çift senkronize kıskaç kapısı (`Kiskac_1/2`) ardından yeşil bayraklı **`Bitis_Cizgisi`** (`(-10.00, 0.00, 152.00)`).

---

## 5. Kullanıcı Arayüzü (UI / HUD) ve Geri Bildirim

Ek kurulum gerektirmeyen, sade ve minimal **IMGUI** tabanlı `Assets/scripts/Sistemler/GameHUD.cs` (1080p referans ölçekli):

- **Oynanış Sırasında Sol Üst:** Yalnızca **saydam arka planlı** (kutusuz, hafif gölgeli beyaz) **`Süre: X.X sn`** göstergesi. Büyük bilgi/telemetri kutuları ve alt yönerge banner'ı varsayılan olarak gizlidir.
- **Bağlamsal Uyarılar (Sadece Gerektiğinde):**
  - Sandık menzilinde: Kompakt **`[E] Sandığı Aç`** etiketi.
  - Sandık açılırken: **`Sandık açılıyor...`** ve ince dolum çubuğu.
- **Oyun Sonu Ekranları:**
  - Elenmede **`ELENDİN!`**, elenme sebebi, süre özeti ve **`Tekrar Dene (R)`** butonu.
  - Bitişte **`TEBRİKLER!`**, süre/çarpma özeti ve **`Tekrar Oyna (R)`** butonu.
- **İsteğe Bağlı Kompakt Panel (`F1`):** Sunum sırasında `F1` tuşuna basılırsa sağ üstte kompakt FPS / Culling / LOD / Toon özet paneli açılır (`O`, `L`, `B`, `T`, `R`, `Esc` kısayolları panel kapalıyken de aktiftir).

---

## 6. Teknik Mimari & Performans Optimizasyonu

### 6.1 4 Katmanlı Culling Mimarisi

1. **Frustum Culling:** Kamera görüş konisi dışındaki nesneler varsayılan olarak çizilmez.
2. **Static Occlusion Culling (Umbra):** Sahnedeki `55` statik nesne (duvarlar, slalom blokları, zemin ve `22` `Building Apartment` arka plan binası) `Occluder Static` + `Occludee Static` işaretlenerek bake alındı (`smallestOccluder = 1`, `smallestHole = 0.25`, `backfaceThreshold = 100`). Duvar/bina arkasında kalan nesneler GPU'ya gönderilmez (`O` tuşu ile canlı aç/kapat).
3. **Per-Layer Spherical Distance Culling (`Assets/scripts/Sistemler/CameraLayerCulling.cs`):** `Dekor` katmanındaki (Layer 6) çevre nesneleri kameradan **`120 m`** ötesinde küresel (`layerCullSpherical = true`) olarak kesilir.
4. **CullingGroup API ile Görünürlük & CPU Culling (`Assets/scripts/Sistemler/VisibilityCullingManager.cs`):**
   - Toplam **`146`** adet `BoundingSphere` (`140` LOD ağaç + `6` dönen engel) takip edilir.
   - Mesafe bantları: **0–20 m (Yakın)**, **20–50 m (Orta)**, **50–100 m (Uzak)**, **100 m+ (Menzil dışı)**.
   - Kamerada görünmeyen dönen engellerin `spinner.enabled` değeri kapatılarak gereksiz `Update()` CPU maliyeti sıfırlanır (fail-safe korumalı).

### 6.2 3 Seviyeli Prosedürel LOD Sistemi (`_Dekor_LOD` — `140` Ağaç)

Parkur çevresindeki `140` ağaçta `LODFadeMode.CrossFade` (`animateCrossFading = true`) geçişli `LODGroup` ve `Assets/Generated/LOD/` altında 6 prosedürel mesh yer alır.

| LOD Seviyesi | Ekran Yüksekliği Eşiği | Mesh Yapısı (Taç + Gövde) | Ağaç Başına Üçgen | Tasarruf | Gölge |
| --- | --- | --- | --- | --- | --- |
| **LOD0** | `≥ %30` | `32×24` küre taç + `16` kenar gövde | `1.568` üçgen | Baz (%0) | Açık |
| **LOD1** | `≥ %12` | `14×10` küre taç + `8` kenar gövde | `296` üçgen | **%81,1** | Açık |
| **LOD2** | `≥ %3` | `6×4` küre taç + `4` kenar gövde | `56` üçgen | **%96,4** | **Kapalı** |
| **Culled** | `< %3` | — | `0` üçgen | **%100** | — |

- **Canlı Demo & Doğrulama (`Assets/scripts/Sistemler/LodDebugController.cs`):**
  - **`L` tuşu:** `MaterialPropertyBlock` kullanarak materyal kopyası (draw call / bellek artışı) üretmeden LOD seviyelerini renklendirir (**Yeşil = LOD0**, **Sarı = LOD1**, **Kırmızı = LOD2**).
  - **`B` tuşu:** `QualitySettings.lodBias` değerini `2.0` ↔ `0.4` arasında değiştirerek uzak LOD geçişlerini yakından gösterir.

### 6.3 Toon Shaders Pro for URP & Duvar Dekorasyonu
- **18 Materyal Toon Hattında:** `5` Blink karakter materyali, `2` Building Apartment materyali, `8` proje materyali ve `3` `Real Materials vol.10 - Patterns` duvar desen materyali `"Toon Shaders Pro/URP/Toon"` (`Toon.shader`, 3 bantlı cel-shading + rim light) shader'ına yükseltildi (sıfır pembe/Built-in materyal).
- **Yükseltilmiş & Desenli Duvarlar (`3.20 m`):** Tüm `31` gri duvar (`wall.prefab` örnekleri, `wall 2..4` ve `_Yeni_Parkur` koridor/slalom duvarları) `1.43 m`'den **`3.20 m`** yüksekliğe çıkarıldı (`y = 0` zemine tam oturur). Uzun/dış duvarlarda **Pattern 08** (`gri.mat`), iç/slalom duvarlarda **Pattern 01** (`Duvar_Desen_Ic.mat`), `_Duvar_Susleri` altındaki üst şerit/korkuluklarda (`31` adet, collider'sız) **Pattern 06** (`Duvar_Ust_Serit.mat`) normal map'li dokuları kullanıldı. `Assets/Generated/Walls/` altındaki dünya ölçekli box-UV mesh'leri sayesinde uzun duvarlarda doku esnemesi (UV stretching) oluşmaz; Umbra Occlusion Culling bake yeniden alındı.
- **Render Graph Dış Çizgi (`OutlineFeature`):** `PC_Renderer.asset` ve `Mobile_Renderer.asset` içine URP Render Graph uyumlu `OutlineFeature` eklendi; `Global Volume` profilinde `HighQualityObjectMaskOutlines` (kalınlık `2`, yumuşatma `1.8`, dış kenar, `70–115 m` mesafe sönümlenmesi) yapılandırıldı. **`T`** tuşuyla anlık açıp kapatılabilir.

### 6.4 Unity `6.6` (`6000.6.12f1`) Kalite Güvencesi
- **Fast Enter Play Mode (Domain Reload Kapalı):** Tüm statik referanslar `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` ile sıfırlanır.
- **Sıfır Hata / Sıfır Uyarı:** `Toon Shaders Pro` içindeki Unity `6.3+` `VolumeComponent.displayName` `CS0618` uyarısı `#if !UNITY_6000_3_OR_NEWER` ile giderildi. Unity 6.5/6.6'da kullanımdan kalkan API'ler kullanılmadı.
- **Tek Tıkla Idempotent Kurulum (`Assets/Editor/SunumKurulum.cs`):** `Tools > Sunum > Hepsini Kur (Oyun + LOD + Culling)` menüsüyle Toon materyalleri, karakter + animator, `14` arka plan bina (`_ArkaPlan_Binalar`), bitiş çizgisi, sandık tuzağı, `112` LOD ağaç, sistem yöneticisi ve Umbra bake tek seferde yeniden oluşturulabilir.
- **Otomatik Doğrulama:** Batch kurulum + Occlusion bake ve kapsamlı Play-Mode smoke test (`SMOKE_CHAR`, `SMOKE_BUILDINGS`, `SMOKE_SHADERS`, `SMOKE_CHEST_RANGE`, `SMOKE_CHEST_ELIM`, `SMOKE_SPINNER_ELIM`, `SMOKE_VICTORY`) `errors=0` ve sıfır uyarı ile tamamlanmıştır.
