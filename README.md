<div align="center">

# Pervaz

**Windows 10 ve 11 için canlı duvar kağıdı, Dinamik Ada ve modern Cam Görev Çubuğu.**

**🇹🇷 Türkçe** · [🇬🇧 English](README.en.md)

[![Son Sürüm](https://img.shields.io/github/v/release/ismailefe1610-ctrl/Pervaz?label=S%C3%BCr%C3%BCm&color=ffc46b)](https://github.com/ismailefe1610-ctrl/Pervaz/releases/latest)
[![Derleme](https://github.com/ismailefe1610-ctrl/Pervaz/actions/workflows/release.yml/badge.svg)](https://github.com/ismailefe1610-ctrl/Pervaz/actions/workflows/release.yml)
[![Lisans](https://img.shields.io/github/license/ismailefe1610-ctrl/Pervaz?label=Lisans)](LICENSE)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011%20x64-0078D6)

[**⬇ Pervaz-Kurulum.exe İndir (En Güncel Sürüm)**](https://github.com/ismailefe1610-ctrl/Pervaz/releases/latest/download/Pervaz-Kurulum.exe)

</div>

---

Pervaz; masaüstü simgelerinin ve açık pencerelerin üstünde kar biriktiren, **13 hazır etkileşimli tema**, **20 farklı saat stili**, sıfırdan duvar kağıdı tasarlayabileceğin bir **Atölye**, ekranın üstünde **Dinamik Ada**, canlı pencere önizlemeli modern bir **Cam Görev Çubuğu** ve **otomatik GitHub güncelleme** desteği sunan hafif bir Windows uygulamasıdır.

## Öne Çıkan Özellikler

- **Canlı Masaüstü & 13 Hazır Tema:** Yılbaşı Gecesi, İpek, Kuzey Işıkları, Sonbahar Ormanı, Sakura Baharı, Cadılar Bayramı, Yağmurlu Şehir, Gün Batımı, Derin Uzay, Derin Deniz, Ateş Böcekleri, Ramazan Geceleri, Sevgililer Günü.
- **Modern Cam Görev Çubuğu & Canlı Pencere Önizleme:**
  - Uygulama simgelerinin üzerine gelince açık tüm pencereleri **canlı görsel kartlar (DWM Thumbnail)** halinde yan yana gösterir; tek tıkla öne getirir veya `✕` ile kapatır.
  - Sistem alanının üzerine gelince anlık **CPU / RAM / Disk** özetini gösterir.
  - 10 cam malzemesi, büyüteç animasyonu, sürükle-bırak sabitleme, dahili Başlat menüsü, Ağ/Wi-Fi, Ses karıştırıcı ve Takvim panelleri.
- **Dinamik Ada:** Ekranın üst ortasında özet, müzik denetimi, ses ritim çubuğu, dosya rafı, Odak (25+5) sayacı, takvim, not ve hızlı duvar kağıdı değiştirici.
- **20 Saat Stili & Düzenleme Atölyesi:** İnce, Kalın, Cam kart, Üst üste, Neon, Kapaklı, Dijital, Halkalar, Kokpit, Renk geçişli, Yazıyla, Şerit, Analog, Klasik + **Nokta Matrisi, Dış Çizgili, Bölünmüş Cam, Sıvı Cam Hap, Yörünge, Dergi**. Fotoğraf/video/slayt canlandırma, 22 efekt ve `.pervaz` dışa aktarma.
- **Modern Arayüz & 5 Vurgu Teması:** Gece Amber, Buz Mavisi, Lavanta, Zümrüt ve Saf Siyah (OLED).
- **Akıllı Güç Koruması:** Tam ekran oyunlarda, masaüstü kapalıyken veya ekran kilitliyken çizimi otomatik durdurur; sıfır gereksiz CPU yükü.
- **Otomatik Güncelleme:** GitHub Releases üzerinden yeni sürüm çıktığında ayarlarını ve duvar kağıtlarını koruyarak kendi içinden günceller.

## Kurulum

1. [Releases](https://github.com/ismailefe1610-ctrl/Pervaz/releases/latest) sayfasından **`Pervaz-Kurulum.exe`** dosyasını indirip çift tıkla ([doğrudan indir](https://github.com/ismailefe1610-ctrl/Pervaz/releases/latest/download/Pervaz-Kurulum.exe)).
2. **Kur**'a, ardından **Bitir**'e bas.

Yönetici izni gerekmez. İlk kurulumda kurulum dosyası henüz dijital imzalı olmadığı için Windows *"Bilgisayarınızı korudu"* uyarısı gösterebilir: **Ek bilgi → Yine de çalıştır** diyebilirsin. Bir kez kurulduktan sonra uygulama sonraki sürümleri kendi içinden otomatik günceller.

Kaldırmak için: **Ayarlar → Uygulamalar → Pervaz → Kaldır**. Yaptığın duvar kağıtları, sen istemedikçe silinmez.

## Kısayollar

| Tuş | İşlev |
| --- | --- |
| `Ctrl+Shift+D` | Hızlı yağış (20 saniye) |
| `Ctrl+Shift+K` | Tema sürprizi (kar küreyici, cadı, balina, meteor yağmuru…) |
| `Ctrl+Shift+P` | Duraklat / Devam et |
| `Ctrl+Alt+Shift+R` | Windows görev çubuğunu anında geri getir |

## Gizlilik ve İnternet

Pervaz hiçbir telemetri veya kişisel veri toplamaz. İnternete yalnızca:
- Hava durumu için bir şehir seçersen ([Open-Meteo](https://open-meteo.com/), 30 dakikada bir),
- Ayarlar'da **Otomatik güncelle** açıksa yeni sürüm kontrolü için (GitHub Releases) bağlanır.

## Kaynaktan Derleme

Visual Studio Build Tools (Roslyn `csc.exe`) ve Windows .NET Framework 4.8 gerekir:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\derle.ps1 -Kurulum
```

| Klasör | İçerik |
| --- | --- |
| `src/host` | Windows uygulaması (C#, .NET Framework 4.8, WPF + WebView2) |
| `src/installer` | Tek dosyalık kurulum ve kaldırma programı |
| `web/engine` | WebGL2 duvar kağıdı motoru, temalar ve 20 saat stili |
| `web/ui` | Ayarlar arayüzü ve duvar kağıdı atölyesi |
| `lib` | Microsoft WebView2 SDK dosyaları (lisansı yanında) |

## Esinlenilen Projeler

- **[FlorianButz/DynamicWin](https://github.com/FlorianButz/DynamicWin)** — Windows için Dinamik Ada fikri ve etkileşim yaklaşımı.
- **[halilozat/kar-masaustu](https://github.com/halilozat/kar-masaustu)** — Masaüstü simgelerinde kar biriktirme, kar küreyici ve kardan adam mahallesi fikri.
- **[Solryn](https://solryn.net/)** — Cam görev çubuğu fikri.

Kod ve çizimler sıfırdan geliştirilmiştir.

## Lisans

Bu proje [MIT Lisansı](LICENSE) altında açık kaynaklıdır.

## Kod İmzalama Politikası

Ücretsiz açık kaynak kod imzalama [SignPath.io](https://signpath.io/) tarafından, sertifika ise [SignPath Foundation](https://signpath.org/) tarafından sağlanmak üzere hazırlanmıştır.
