# YMH219-ImageClassifier

**Ad Soyad:** Avşin Pelin Bilgiç  
**Öğrenci No:** 250541067  
**Ders:** Nesne Tabanlı Programlama (YMH 219) — Ek Uygulama Ödevi

## Proje Amacı
ML.NET kullanarak bir görüntünün hangi kategoriye ait olduğunu tahmin eden bir Windows Forms uygulaması.
Model uygulamanın içinden (kodla, transfer öğrenme ile) eğitilir, kaydedilir ve tahmin için tekrar yüklenir.

## Kullanılan Teknolojiler / NuGet Paketleri
- C# / .NET 10, Windows Forms, Visual Studio
- `Microsoft.ML` 3.0.1
- `Microsoft.ML.ImageAnalytics` 3.0.1
- `Microsoft.ML.Vision` 3.0.1 (MobileNetV2 ile transfer öğrenme)
- `SciSharp.TensorFlow.Redist` 2.3.1 (TensorFlow CPU çalışma zamanı)

## Veri Seti ve Eğitim Ortamı
- **Veri seti:** TensorFlow Flowers (`flower_photos`) — https://download.tensorflow.org/example_images/flower_photos.tgz
- **Kategoriler (3):** `daisy`, `roses`, `sunflowers` — her kategoriden 100 görüntü (toplam 300)
- **Eğitim/doğrulama ayrımı:** %80 / %20
- **Eğitim ortamı:** CPU (12th Gen Intel Core i7-12700H), GPU kullanılmadı
- **Eğitim süresi:** yaklaşık 24 saniye (20 epoch)
- **Doğrulama doğruluğu:** yaklaşık %93,9

## Kurulum ve Çalıştırma
1. Depoyu klonlayın:
   ```
   git clone https://github.com/Avsin-Pelin-Bilgic/YMH219-ImageClassifier.git
   ```
2. `YMH219-ImageClassifier.sln` dosyasını Visual Studio ile açın (".NET desktop development" iş yükü ve .NET 10 SDK gerekir). NuGet paketleri otomatik geri yüklenir.
3. Derleyip çalıştırın (F5).
4. Veri seti klasörünü hazırlayın (her kategori için bir alt klasör):
   ```
   Veriseti/
   ├── daisy/
   ├── roses/
   └── sunflowers/
   ```
5. Uygulamada **"1) Veri Seti Seç ve Modeli Eğit"** ile `Veriseti` klasörünü seçin. İlk eğitimde hazır MobileNetV2 modeli indirilir, bu yüzden internet gerekir.
6. Eğitim bitince **"2) Görüntü Seç ve Tahmin Et"** ile bir görüntü seçin.

Model `bin/.../Model/model.zip` olarak kaydedilir; uygulama sonraki açılışlarda otomatik yükler.
Veri seti ve model dosyası depoya eklenmemiştir (`.gitignore`).

## Uygulamanın Temel Özellikleri
- Etiketli klasör yapısından model eğitimi (en az 2 kategori)
- Görüntü seçme ve `PictureBox` içinde gösterme
- Tahmin edilen kategori ve güven skoru
- Tüm sınıfların olasılık listesi *(isteğe bağlı)*
- Bir klasördeki tüm görüntüleri toplu tahmin *(isteğe bağlı)*
- Tahmin sonuçlarını CSV dosyasına kaydetme *(isteğe bağlı)*
- Hata yönetimi: bulunamayan/geçersiz görüntü, eksik/bozuk model, yetersiz veri seti

## Proje Yapısı
```
ImageClassifier/
├── Models/      ImageData, ModelInput, ModelOutput, PredictionResult
├── Services/    ModelTrainer, ImageClassifierService, ResultExporter, ImageFileHelper
├── MainForm.cs  Arayüz
└── Program.cs
```

## Ekran Görüntüleri

**Eğitim tamamlandı**

![Eğitim tamamlandı](docs/Ekran1.png)

**Tahmin sonucu (kategori, güven skoru, tüm sınıf olasılıkları)**

![Tahmin sonucu](docs/Ekran3.png)

**Klasör için toplu tahmin**

![Toplu tahmin](docs/Ekran4.png)

## Bilinen Sınırlamalar / Geliştirme Notları
- Yalnızca Windows (Windows Forms) ve x64 desteklenir.
- Model yalnızca eğitildiği 3 çiçek kategorisini tanır; başka bir nesneyi de bu 3 sınıftan birine atar.
- Her kategoride en az 5 görüntü gerekir.
- Toplu tahmin seçilen klasörün alt klasörlerine bakmaz.
- İlk eğitimde hazır modelin indirilmesi için internet bağlantısı gerekir.
- Geliştirme fikirleri: eğitim ilerlemesini yüzde olarak göstermek, farklı mimariler seçtirmek, alt klasörleri de taramak.
