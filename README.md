# FS2 (v2.1)

Format sonrası bir bilgisayarı tek tıkla kullanıma hazır hale getiren Windows programı. Sürücüleri, temel programları ve Windows güncellemelerini sırayla kurar; aradaki yeniden başlatmaları kendisi yapar ve her açılışta kaldığı yerden otomatik devam eder. Başında beklemeye gerek yok.

## Akış

Program işi üç aşamada, soldan sağa yürütür:

1. **Sürücüler** — Windows Update'ten eksik sürücüleri bulur ve kurar. Yeniden başlatır, tekrar arar; yeni sürücü kalmayana kadar bunu tekrarlar (en fazla 5 tur).
2. **Programlar** — Seçili programları internetten son sürümüyle, sessizce kurar. Bitince yeniden başlatır.
3. **Windows Update** — Eksik Windows güncellemelerini kurar. Yeniden başlatır, kalan güncellemelere bakar; güncelleme kalmayana kadar döner (en fazla 5 tur).

Sonunda "Tüm işlemler bitti" yazar ve bilgisayar kullanıma hazırdır.

## Özellikler

### Otomatik yeniden başlatma ve kaldığı yerden devam
- Her aşama gerektiğinde bilgisayarı kendisi yeniden başlatır.
- Yeniden başlatmadan önce 15 saniye geri sayar; **İptal** ile durdurabilirsin (iptal edersen sonraki açılışta yine kaldığı yerden devam eder).
- Açılışta oturum açılınca program kendiliğinden, yönetici yetkisiyle açılıp devam eder. Bunun için kurulum süresince geçici bir Görev Zamanlayıcı görevi oluşturur ve iş bitince siler.
- Hangi adımların seçildiği ve nereye kadar gelindiği kaydedilir; yarıda kesilse bile baştan başlamaz.

### Sürekli görünen rapor
- Pencere üç bölümlüdür (Sürücüler · Programlar · Windows Update). Çalışan bölüm mavi çerçeveyle belli olur.
- Her bölüm ne kurduğunu tek tek listeler: ✓ kuruldu, ✗ hata.
- Bu liste yeniden başlatmalardan sonra da durur. En sona kadar, programın baştan beri ne yaptığını görürsün.
- Alt kısımda anlık durum ve ilerleme çubuğu vardır.

### Kurulan programlar
İnternetten son sürümleriyle, "ileri-ileri" olmadan sessizce kurulur:

- **Google Chrome** — kurumsal MSI
- **WinRAR (Türkçe)** — son sürüm rarlab.com'dan otomatik bulunur
- **Microsoft 365 (Office)** — Office Deployment Tool ile, Türkçe
- **Dosbil Destek** — uzaktan destek programı
- **Java 8** — varsayılan olarak **işaretsiz**, istenirse seçilir

İstediğini seç, istemediğinin tikini kaldır; atlanır.

### Windows güncellemeleri
- Sürücü ve güncelleme işlemleri doğrudan Windows Update Agent (COM) üzerinden yapılır; indirme ve kurulum sessizdir.
- Bir turda kurulan güncelleme olursa yeniden başlatıp kalanlara bakar, böylece arka arkaya gelen güncellemeler tek seferde tamamlanır.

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
mcs -target:winexe -codepage:utf8 -win32res:assets/app.res -resource:assets/logo96.png,logo96.png -r:System.Windows.Forms.dll -r:System.Drawing.dll -out:FS2.exe src/FS2.cs
```

## Hazırlayan

Önsel Özden
