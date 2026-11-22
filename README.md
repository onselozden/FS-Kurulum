# Format Sonrası Kurulum (FS Kurulum)

Format sonrası temel programları tek tıkla, sorusuz ve sessiz kuran küçük bir Windows programı.

Listeden programları seç, **Kur**'a bas. Her program internetten son sürümüyle indirilir ve arka planda kurulur; ileri-ileri yok.

## Kurulan programlar

- Google Chrome (kurumsal MSI)
- WinRAR (Türkçe, son sürüm rarlab.com'dan)
- Microsoft 365 (Office) – Office Deployment Tool ile, Türkçe
- Dosbil Destek (uzaktan destek)
- Java 8 (varsayılan işaretsiz)

## Özellikler

- Tek dosya, kurulum gerektirmez (~50 KB)
- Satır satır durum ve ilerleme çubukları
- Beyaz / siyah tema
- Yönetici izniyle çalışır (UAC)

## İndirme

[Releases](../../releases) sayfasından `FS-Kurulum.exe`'yi indir.

Program imzasız olduğu için Windows "Bilinmeyen yayımcı" uyarısı verebilir: **Ek bilgi → Yine de çalıştır**.

## Derleme

Windows (.NET Framework csc):

```
rc assets\app.rc
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /codepage:65001 /win32res:assets\app.res /resource:assets\logo96.png,logo96.png /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:FS-Kurulum.exe src\FSKurulum.cs
```

Linux (Mono + mingw windres):

```
cd assets && x86_64-w64-mingw32-windres --preprocessor=cat -c 1254 -i app.rc -O res -o app.res && cd ..
mcs -target:winexe -codepage:utf8 -win32res:assets/app.res -resource:assets/logo96.png,logo96.png -r:System.Windows.Forms.dll -r:System.Drawing.dll -out:FS-Kurulum.exe src/FSKurulum.cs
```

## Hazırlayan

Önsel Özden
