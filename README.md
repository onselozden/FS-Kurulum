# DosbilFS v2

Format sonrası tek tık: sürücüler, programlar ve Windows güncellemeleri. Yeniden başlatmaları kendisi yapar, kaldığı yerden devam eder.

## Akış

1. Windows Update'ten eksik sürücüler → yeniden başlat, yeni sürücü kalmayana kadar tekrar (en fazla 5 tur)
2. Programlar: Chrome, WinRAR, Office 365, Dosbil Destek, Java (varsayılan işaretsiz) → yeniden başlat
3. Windows güncellemeleri → yeniden başlat, yeni güncelleme kalmayana kadar tekrar (en fazla 5 tur)

Yeniden başlatmadan sonra oturum açılınca program kendiliğinden açılır ve devam eder (zamanlanmış görev "DosbilFS"). İş bitince görev ve geçici dosyalar silinir.

Pencere 3 bölümlüdür (Sürücüler · Programlar · Windows Update); her bölümde kurulanların raporu yeniden başlatmalardan sonra da durur. 1366x768 ekrana sığar.

## İndirme

[Releases](../../releases) sayfasından `DosbilFS.exe`. Eski sürüm (v1, FS-Kurulum.exe) de Releases'te duruyor. Yönetici olarak çalışır.

## Derleme (Linux)

```
cd assets && x86_64-w64-mingw32-windres --preprocessor=cat -c 1254 -i app.rc -O res -o app.res && cd ..
mcs -target:winexe -codepage:utf8 -win32res:assets/app.res -resource:assets/logo96.png,logo96.png -r:System.Windows.Forms.dll -r:System.Drawing.dll -out:DosbilFS.exe src/DosbilFS.cs
```

## Hazırlayan

Önsel Özden
