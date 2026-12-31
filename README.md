# FS2 (v2.9)

Format sonrası bir bilgisayarı tek tıkla kullanıma hazır hale getiren Windows programı. Sürücüleri, temel programları ve Windows güncellemelerini sırayla kurar; gereksiz yere yeniden başlatmaz — her şeyi kurar, yalnızca gerekiyorsa en sonda bir kez yeniden başlatır.

## Akış

Program işi üç aşamada, soldan sağa yürütür:

İki iş kolu **aynı anda** çalışır, böylece en kısa sürede biter:

- **Windows Update kolu:** önce sürücüler, sonra Windows güncellemeleri. (Windows aynı anda tek update kurulumu yaptığı için bu ikisi kendi aralarında sırayla gider.)
- **Program kolu:** Chrome, WinRAR, Dosbil Destek, Java; en sonda Office. Bu kol, Windows Update koluyla **aynı anda** yürür — yani sürücü/güncelleme inerken programlar, Office kurulurken güncellemeler kurulabilir.

Aşamalar arasında yeniden başlatma yok. Sadece sürücü veya güncelleme yeniden başlatma istiyorsa, **en sonda bir kez** yeniden başlatır; istemiyorsa hiç başlatmaz.

## Özellikler

### Bölümleri aç/kapa
- Üstte üç buton: **Sürücüler · Programlar · Windows Update**. Her birini tek tıkla açıp kapatabilirsin.
- Kapatılan bölüm atlanır ve sönük görünür. İstediğin kombinasyonu seçebilirsin (ör. sadece sürücü, ya da sürücü + program, güncelleme kapalı).
- Programlar bölümünde ayrıca her programı tek tek seçebilirsin.

### Paralel kurulum (zamanı iyi kullanır)
- Windows Update (sürücü + güncelleme) ile program kurulumları aynı anda yürür; internet boş beklemez.
- Office en sona bırakılır ama diğer işler biterken o da kurulmaya devam edebilir.
- Aynı anda iki kurulum çakışırsa (Windows Installer kilidi) program bekleyip otomatik tekrar dener.

### Az yeniden başlatma
- Aşamalar arasında yeniden başlatmaz; sürücü, program ve güncellemelerin hepsini tek seferde kurar.
- Yeniden başlatma yalnızca sürücü veya güncelleme gerçekten gerektiriyorsa, **en sonda bir kez** yapılır.
- Yeniden başlatmadan önce 15 saniye geri sayar; **İptal** ile durdurup istediğin zaman elle yeniden başlatabilirsin.
- Hiçbir şey yeniden başlatma istemezse "Yeniden başlatma gerekmedi" yazar ve biter.

### Sürekli görünen rapor
- Pencere üç bölümlüdür (Sürücüler · Programlar · Windows Update). Çalışan bölüm mavi çerçeveyle belli olur.
- Her bölüm ne kurduğunu tek tek listeler: ✓ kuruldu, ✗ hata.
- Bu liste yeniden başlatmalardan sonra da durur.
- Alt kısımda anlık durum ve ilerleme çubuğu vardır.

### Online / Offline (internetsiz kurulum)
- Pencere: üstte geniş **Programlar** kartı, altta yan yana **Sürücüler** ve **Windows Update**.
- Her programın yanında **Online | Offline** seçici var.
  - **Offline**'a basınca o programın paketi FS2.exe'nin yanındaki `Paket` klasörüne iner; yanında **Paket indirildi · tarih** yazar (yeşil). Program paketten, internetsiz kurulur.
  - **Online**'da program internetten, en son sürümüyle kurulur (turuncu). İndirilmiş paket silinmez, sonra tekrar Offline'a alınabilir.
  - **Paketi güncelle** butonu paketi yeniden indirir, tarihi yenilenir.
- Office paketi: Microsoft 365 ProPlus, Türkçe, 64 bit, soru sormadan kurulur (~4 GB).
- Sürücüler ve Windows Update internet ister; internet yoksa atlanır.
- FS2 klasörünü (FS2.exe + Paket) USB'ye/NAS'a kopyalayıp her yerde kullanabilirsin. Exe kurulumlar NAS'tan/flaştan doğrudan çalışır; Chrome paketi exe olarak iner; sadece eski msi paketleri ve Office önce bilgisayara kopyalanır.

### Kurulan programlar
- Chrome ile birlikte **uBlock Origin Lite** reklam engelleyici önerilir: Chrome ilk açılışta "Yeni eklenti eklendi" der, Etkinleştir'e basılır (zorunlu değil, kaldırılabilir).
İnternetten son sürümleriyle, "ileri-ileri" olmadan sessizce kurulur:

- **Google Chrome** — kurumsal MSI
- **WinRAR (Türkçe)** — son sürüm rarlab.com'dan otomatik bulunur
- **Adobe Reader (Türkçe)** — çevrimdışı Türkçe kurulum, sessiz
- **K-Lite Codec Pack** — Standard sürüm, codecguide.com'dan son sürüm
- **AnyDesk** — her zaman son sürüm, sessiz kurulum (otomatik başlat)
- **Microsoft 365 ProPlus (Office)** — Office Deployment Tool ile, Türkçe, sessiz
- **Dosbil Destek** — uzaktan destek programı
- **Java 8**

Varsayılan işaretli gelenler: **Chrome, WinRAR, Dosbil Destek, Office**. Adobe Reader, K-Lite, AnyDesk ve Java işaretsiz gelir.

İstediğini seç, istemediğinin tikini kaldır; atlanır.

### Windows güncellemeleri
- Sürücü ve güncelleme işlemleri doğrudan Windows Update Agent (COM) üzerinden yapılır; indirme ve kurulum sessizdir.
- Bulunan güncellemeler tek geçişte kurulur. (Yeni güncellemelerin çıkması için ara yeniden başlatma yapılmaz; gerekirse programı tekrar çalıştırabilirsin.)

### Arayüz
- Beyaz (açık) ve siyah (koyu) tema; seçim kayıtlı kalır.
- Küçük puntolarla, pencere **1366×768 (HD ready)** ekranlara ve eski notebooklara sığacak şekilde tasarlandı.
- Logo, "Hazırlayan" bilgisi ve Hakkında penceresi.

### Güvenli ve temiz çalışma
- Harici komut (schtasks.exe, shutdown.exe, cmd.exe) çağırmaz; tüm işleri Windows'un kendi API'leri ile yapar (Görev Zamanlayıcı COM, shutdown API). Böylece sezgisel antivirüs yanlış alarmlarına takılmaz.
- İşlem boyunca bilgisayarın uykuya geçmesini engeller.
- İş bitince oluşturduğu görevi ve geçici dosyaları temizler; geride iz bırakmaz.
- Tek dosya, kurulum gerektirmez. Yönetici yetkisiyle çalışır (UAC).

## İndirme

[Releases](../../releases) sayfasından `FS2.exe`'yi indir ve yönetici olarak çalıştır.

Program imzasız olduğu için Windows "Bilinmeyen yayımcı" (SmartScreen) uyarısı verebilir: **Ek bilgi → Yine de çalıştır**.

## Derleme

Windows (.NET Framework csc) ile derleme GitHub Actions üzerinden otomatik yapılır (`.github/workflows/build.yml`).

Linux'ta (Mono + mingw windres):

```
cd assets && x86_64-w64-mingw32-windres --preprocessor=cat -c 1254 -i app.rc -O res -o app.res && cd ..
mcs -target:winexe -codepage:utf8 -win32res:assets/app.res -resource:assets/logo96.png,logo96.png -resource:assets/logo.ico,logo.ico -r:System.Windows.Forms.dll -r:System.Drawing.dll -out:FS2.exe src/FS2.cs
```

## Hazırlayan

Önsel Özden

## Güncelleme
Program açılınca yeni sürüme kendisi bakar. Yeni sürüm varsa sağ üstte mavi **Güncelle** düğmesi çıkar; basınca indirir, kendini yeniler ve yeniden açılır.
