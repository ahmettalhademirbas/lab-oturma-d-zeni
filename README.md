# Bilgisayar Laboratuvarı Oturma Düzeni (C# WinForms)

Okul bilgisayar laboratuvarlarında öğrencileri mevcut masalara adil ve rastgele bir şekilde yerleştirmek için geliştirilmiş, internetsiz çalışan Windows masaüstü (WinForms) uygulamasıdır.

## Temel Özellikler

* **Rastgele ve Adil Yerleştirme:** Kriptografik rastgelelik (`RNGCryptoServiceProvider`) ile Fisher-Yates algoritması kullanır; tekrar karıştırıldığında öğrencilerin mümkün olduğunca bir önceki masasına düşmemesini hedefler.
* **Öğrenci Yönetimi & Devamsızlık:** Öğrenci ekleme, düzenleme, silme ve tek tıkla **Devamsız** işaretleme. Devamsız işaretlenen öğrenciler rastgele dağıtımda masalara yerleştirilmez ve sağ panelde ayrı gösterilir.
* **Toplu Öğrenci Yapıştırma:** Excel, e-Okul veya metin belgesinden kopyalanan öğrenci listesini (`101 Ahmet Yılmaz`, `102 - Ayşe Demir`, sekme ayrımlı veya yalnızca `Ad Soyad`) tek seferde içe aktarma.
* **Masa Yönetimi:** Varsayılan **20 masa** (`Masa 1` – `Masa 20`) ile başlar. Yeni masa ekleme, yeniden adlandırma, silme ve numara sırasını bozmadan **Arızalı (Devre Dışı)** yapma.
* **Manuel Düzenleme & Açıkta Kalanlar:** İki masa kartına sırayla tıklayarak öğrencilerin yerini değiştirme; aktif masa sayısından fazla öğrenci varsa artanları **Açıkta Kalan Öğrenciler** panelinde görüntüleyip seçili masaya atayabilme.
* **Kurulumsuz JSON Kalıcılığı:** Tüm veriler uygulamanın yanındaki `lab_data.json` dosyasında (otomatik `.bak` yedekli) saklanır.

## Teknoloji ve Uyumluluk

* **Platform:** C# / `.NET Framework 4.7.2` (WinForms)
* **İşletim Sistemi:** Windows 7 SP1, Windows 8.1, Windows 10, Windows 11
* **Bağımlılık:** Harici NuGet/DLL bağımlılığı yoktur; tek `.exe` olarak çalışır.

## Derleme ve Çalıştırma

```powershell
dotnet build LabOturmaDuzeni/LabOturmaDuzeni.csproj -c Release
```

Derleme sonrası çalıştırılabilir dosya `LabOturmaDuzeni/bin/Release/net472/LabOturmaDuzeni.exe` konumunda oluşturulur.

## Proje Yapısı

```text
LabOturmaDuzeni/
├── Controls/   # DeskCardControl (görsel masa kartı)
├── Forms/      # MainForm, ManageStudentsForm, ManageDesksForm
├── Models/     # Student, Desk, AppData
└── Services/   # JsonDataService, ShuffleService, BulkStudentParser
```
