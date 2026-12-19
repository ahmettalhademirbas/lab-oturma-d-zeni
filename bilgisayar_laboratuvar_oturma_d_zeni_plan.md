# Proje Planı: Bilgisayar Laboratuvarı Oturma Düzeni Uygulaması (C# WinForms)

> **Durum:** Plan onaylandı ve geliştirme aşamasına geçildi.

---

## 1. Projenin Amacı ve Kapsamı
Okuldaki bilgisayar laboratuvarında kullanılmak üzere geliştirilen, internetsiz (lokal) çalışan bir masaüstü (Windows Forms) uygulamasıdır. Kayıtlı öğrencileri laboratuvardaki aktif masalara rastgele ve adil bir şekilde yerleştirir; öğretmenin öğrenci ve masa listesini dinamik olarak yönetmesine olanak tanır.

### Kesinleşen Kapsam Kararları
* **Sınıf Yapısı:** Tek sınıf (tek öğrenci listesi).
* **Başlangıç Masa Sayısı:** İlk açılışta **20 adet masa** (`Masa 1` – `Masa 20`) hazır olarak oluşturulur.
* **İşletim Sistemi Uyumluluğu:** **Windows 7 SP1**, Windows 8.1, Windows 10 ve Windows 11 uyumlu (**`.NET Framework 4.7.2`**, `.NET Framework 4.7.2` ve `4.8+` üzerinde ek DLL gerektirmeden tek `.exe` olarak çalışır).
* **Veri Kalıcılığı:** Kurulumsuz, harici bağımlılıksız **JSON** (`lab_data.json`, otomatik `.bak` yedekli).

---

## 2. Fonksiyonel Gereksinimler

### A. Öğrenci Yönetimi
* **Tekli Ekleme / Düzenleme / Silme:** Okul No, Ad Soyad ve katılım durumu (Mevcut / Devamsız).
* **Toplu Yapıştırma (İçe Aktarma):** Excel, e-Okul veya metin belgesinden kopyalanan öğrenci listesini satır satır (`OkulNo Ad Soyad`, `OkulNo - Ad Soyad`, sekme/virgül ayrımlı veya yalnızca `Ad Soyad`) tek seferde ekleme.
* **Devamsızlık Kuralı:** Devamsız olarak işaretlenen öğrenciler **rastgele dağıtımda masalara kesinlikle dağıtılmaz**. Daha önce bir masada oturan öğrenci devamsız işaretlenirse oturduğu masa otomatik olarak boşaltılır.

### B. Masa Yönetimi
* **Varsayılan Durum:** Uygulama ilk açıldığında 20 masa hazır olarak gelir.
* **Ekleme / Yeniden Adlandırma / Silme:** Öğretmen yeni masa ekleyebilir (ör. `Masa 21`), masa adını değiştirebilir veya masa silebilir.
* **Masa Silme Kuralı:** Üzerinde öğrenci bulunan bir masa silinmek istendiğinde onay uyarısı gösterilir; onaylanırsa masa silinir ve öğrenci açıkta kalanlar listesine düşer.
* **Arızalı / Devre Dışı Bırakma:** Masayı silmeden (numara düzenini bozmadan) arızalı/pasif yapabilme. Pasife alınan masadaki öğrenci otomatik boşa düşer ve dağıtımda bu masaya öğrenci atanmaz.

### C. Rastgele Yerleştirme Motoru
* **Algoritma:** Kriptografik rastgelelik (`RNGCryptoServiceProvider`) ile **Fisher-Yates** karıştırma.
* **Filtreleme:** Yalnızca **Mevcut (gelmiş)** öğrenciler ve **Aktif (arızasız)** masalar dağıtıma dahil edilir.
* **Uç Durumlar:**
  * *Mevcut öğrenci sayısı > Aktif masa sayısı:* Fazla öğrenciler sağ paneldeki **"Açıkta Kalan Öğrenciler"** listesinde gösterilir.
  * *Mevcut öğrenci sayısı < Aktif masa sayısı:* Artan masalar **"Boş"** olarak işaretlenir.
  * *Tekrar Karıştırma (Re-shuffle):* Mümkün olduğunca öğrencilerin bir önceki oturdukları masaya tekrar düşmemesi hedeflenir.
* **Manuel Yer Değiştirme:** Dağıtım sonrası iki masa kartına sırayla tıklayarak öğrencilerin yerini kolayca değiştirebilme.

### D. Veri Kalıcılığı
* Tüm öğrenci listesi, masa listesi, sütun düzeni ve son oturma planı `lab_data.json` dosyasında UTF-8 formatında okunabilir şekilde saklanır.
* Kayıt sırasında önce geçici dosyaya yazılıp mevcut dosya `.bak` olarak yedeklenerek veri bozulması engellenir.

---

## 3. Mimari ve Klasör Yapısı (`LabOturmaDuzeni`)
* **Platform:** C# / `.NET Framework 4.7.2` (WinForms)
* **JSON Serileştirme:** Yerleşik `System.Runtime.Serialization.Json.DataContractJsonSerializer` (harici NuGet/DLL bağımlılığı yok, tek `.exe` çıktısı).
* **Katmanlar (Model – Service – UI):**
  * `Models/`: `Student.cs`, `Desk.cs`, `AppData.cs`
  * `Services/`: `JsonDataService.cs`, `ShuffleService.cs`, `BulkStudentParser.cs`
  * `Controls/`: `DeskCardControl.cs`
  * `Forms/`: `MainForm.cs`, `ManageStudentsForm.cs`, `ManageDesksForm.cs`

---

## 4. Arayüz (UI) Tasarımı
* **Ana Ekran (`MainForm`):**
  * **Üst Araç Çubuğu:** `Rastgele Yerleştir`, `Öğrenci Yönetimi`, `Masa Yönetimi`, `Düzeni Temizle`, `Düzeni Kaydet` butonları ve ızgara sütun sayısı seçimi (3–6 sütun).
  * **Orta Alan:** Masa kartlarını renk kodlarıyla (Dolu / Boş / Arızalı / Seçili) gösteren kaydırılabilir ızgara.
  * **Sağ Panel:** **Açıkta Kalan Öğrenciler** listesi ve altında bilgi amaçlı **Devamsız Öğrenciler** listesi.
  * **Alt Durum Çubuğu (`StatusStrip`):** Toplam/Mevcut/Devamsız öğrenci, Aktif/Toplam masa, Boş masa ve Açıkta kalan öğrenci sayıları.
* **Öğrenci Yönetimi (`ManageStudentsForm`):** Katılım kutucuklu öğrenci tablosu + Tekli Ekle/Düzenle ve Toplu Yapıştır sekmeleri.
* **Masa Yönetimi (`ManageDesksForm`):** Masa listesi, masa ekleme/silme, ad değiştirme ve Aktif/Arızalı geçişi.

---

## 5. Geliştirme Aşamaları (Yol Haritası)
1. **Faz 1:** Proje iskeleti, veri modelleri (`Student`, `Desk`, `AppData`) ve `JsonDataService` / `ShuffleService` / `BulkStudentParser`.
2. **Faz 2:** Öğrenci Yönetimi (tekli + toplu yapıştırma + devamsızlık) ve Masa Yönetimi ekranları.
3. **Faz 3:** Ana ekran, görsel `DeskCardControl` bileşeni, sağ bilgi paneli ve manuel yer değiştirme.
4. **Faz 4:** Derleme, `.NET Framework 4.7.2` uyumluluk testi ve tek `.exe` doğrulaması.
