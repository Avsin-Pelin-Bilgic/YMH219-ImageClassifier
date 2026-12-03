using ImageClassifier.Models;
using ImageClassifier.Services;

namespace ImageClassifier;

public sealed class MainForm : Form
{
    private readonly ImageClassifierService _classifier = new();
    private readonly ModelTrainer _trainer = new();
    private readonly string _modelPath = Path.Combine(AppContext.BaseDirectory, "Model", "model.zip");
    private List<PredictionResult> _batchResults = new();

    private readonly Button btnTrain = new() { Text = "1) Veri Seti Seç ve Modeli Eğit" };
    private readonly Button btnLoadModel = new() { Text = "Model Yükle (.zip)" };
    private readonly Button btnPredict = new() { Text = "2) Görüntü Seç ve Tahmin Et" };
    private readonly Button btnBatch = new() { Text = "Klasörü Toplu Tahmin Et" };
    private readonly Button btnExport = new() { Text = "Sonuçları CSV'ye Kaydet" };

    private readonly PictureBox pictureBox = new()
    {
        Dock = DockStyle.Fill,
        SizeMode = PictureBoxSizeMode.Zoom,
        BorderStyle = BorderStyle.FixedSingle,
        BackColor = Color.WhiteSmoke
    };
    private readonly Label lblResult = new()
    {
        Text = "Tahmin: -",
        AutoSize = true,
        Font = new Font("Segoe UI", 16f, FontStyle.Bold),
        Margin = new Padding(6)
    };
    private readonly Label lblConfidence = new()
    {
        Text = "Güven skoru: -",
        AutoSize = true,
        Font = new Font("Segoe UI", 12f),
        Margin = new Padding(6, 0, 6, 6)
    };
    private readonly ListView lstScores = new()
    {
        Dock = DockStyle.Fill,
        View = View.Details,
        FullRowSelect = true,
        GridLines = true
    };
    private readonly TextBox txtLog = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        BackColor = Color.White
    };
    private readonly ProgressBar progress = new()
    {
        Dock = DockStyle.Bottom,
        Style = ProgressBarStyle.Marquee,
        Height = 8,
        Visible = false
    };
    private readonly Label lblStatus = new()
    {
        Dock = DockStyle.Bottom,
        Height = 24,
        TextAlign = ContentAlignment.MiddleLeft,
        Text = "Hazır."
    };

    public MainForm()
    {
        Text = "ML.NET Görüntü Sınıflandırıcı — YMH219";
        ClientSize = new Size(1050, 700);
        MinimumSize = new Size(900, 600);
        StartPosition = FormStartPosition.CenterScreen;

        BuildUi();
        WireEvents();
        UpdateButtons();

        Load += (_, _) => TryAutoLoadModel();
        FormClosed += (_, _) =>
        {
            _classifier.Dispose();
            pictureBox.Image?.Dispose();
        };
    }

    // ---------------------------------------------------------------- UI kurulumu
    private void BuildUi()
    {
        var top = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 52,
            Padding = new Padding(6),
            WrapContents = false
        };
        foreach (var b in new[] { btnTrain, btnLoadModel, btnPredict, btnBatch, btnExport })
        {
            b.AutoSize = true;
            b.Height = 34;
            b.Margin = new Padding(4);
            b.Padding = new Padding(8, 0, 8, 0);
            top.Controls.Add(b);
        }

        lstScores.Columns.Add("Kategori", 200);
        lstScores.Columns.Add("Olasılık", 100, HorizontalAlignment.Right);

        var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        right.Controls.Add(lblResult, 0, 0);
        right.Controls.Add(lblConfidence, 0, 1);
        right.Controls.Add(lstScores, 0, 2);

        var main = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(8)
        };
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        main.Controls.Add(pictureBox, 0, 0);
        main.Controls.Add(right, 1, 0);

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 190, Padding = new Padding(8, 0, 8, 0) };
        bottom.Controls.Add(txtLog);
        bottom.Controls.Add(progress);

        // Fill kontrolü önce eklenir, kenar kontrolleri sonra.
        Controls.Add(main);
        Controls.Add(bottom);
        Controls.Add(lblStatus);
        Controls.Add(top);
    }

    private void WireEvents()
    {
        btnTrain.Click += async (_, _) => await OnTrainAsync();
        btnLoadModel.Click += (_, _) => OnLoadModel();
        btnPredict.Click += async (_, _) => await OnPredictAsync();
        btnBatch.Click += async (_, _) => await OnBatchAsync();
        btnExport.Click += (_, _) => OnExport();
    }

    // ---------------------------------------------------------------- Olay işleyicileri
    private async Task OnTrainAsync()
    {
        using var dlg = new FolderBrowserDialog
        {
            Description = "Alt klasörleri kategori olan veri seti klasörünü seçin (ör. Veriseti\\Kedi, Veriseti\\Kopek)",
            UseDescriptionForTitle = true
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;

        var confirm = MessageBox.Show(
            "Eğitim bilgisayarınıza göre birkaç dakika sürebilir.\n" +
            "İlk çalıştırmada hazır model indirileceği için internet bağlantısı gerekir.\n\nBaşlansın mı?",
            "Eğitimi başlat", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes) return;

        SetBusy(true, "Model eğitiliyor...");
        try
        {
            string dataset = dlg.SelectedPath;
            var summary = await Task.Run(() => _trainer.Train(dataset, _modelPath, Log));
            _classifier.LoadModel(_modelPath);

            Log($"Eğitim tamamlandı ({summary.Duration:mm\\:ss}). Kategoriler: {string.Join(", ", _classifier.Labels)}");
            MessageBox.Show(
                $"Eğitim tamamlandı.\nKategori: {summary.CategoryCount}\nGörüntü: {summary.ImageCount}\nSüre: {summary.Duration:mm\\:ss}",
                "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            ShowError("Eğitim başarısız oldu", ex);
        }
        finally
        {
            SetBusy(false, "Hazır.");
        }
    }

    private void OnLoadModel()
    {
        using var dlg = new OpenFileDialog { Filter = "ML.NET modeli|*.zip", Title = "Model dosyasını seçin" };
        if (dlg.ShowDialog() != DialogResult.OK) return;

        try
        {
            _classifier.LoadModel(dlg.FileName);
            Log($"Model yüklendi: {dlg.FileName}");
            Log($"Kategoriler: {string.Join(", ", _classifier.Labels)}");
        }
        catch (Exception ex)
        {
            ShowError("Model yüklenemedi", ex);
        }
        UpdateButtons();
    }

    private async Task OnPredictAsync()
    {
        using var dlg = new OpenFileDialog
        {
            Filter = "Görüntüler|*.jpg;*.jpeg;*.png;*.bmp",
            Title = "Tahmin edilecek görüntüyü seçin"
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;

        string path = dlg.FileName;
        try
        {
            ShowImage(path);
        }
        catch (Exception ex) when (ex is ArgumentException or FileNotFoundException or IOException or OutOfMemoryException)
        {
            ShowError("Görüntü açılamadı", ex);
            return;
        }

        SetBusy(true, "Tahmin yapılıyor...");
        try
        {
            var result = await Task.Run(() => _classifier.Predict(path));
            ShowResult(result);
            Log($"{Path.GetFileName(path)} -> {result.Label} (%{result.Confidence * 100:F2})");
        }
        catch (Exception ex)
        {
            ResetResult();
            ShowError("Tahmin yapılamadı", ex);
        }
        finally
        {
            SetBusy(false, "Hazır.");
        }
    }

    private async Task OnBatchAsync()
    {
        using var dlg = new FolderBrowserDialog { Description = "Görüntülerin bulunduğu klasörü seçin", UseDescriptionForTitle = true };
        if (dlg.ShowDialog() != DialogResult.OK) return;

        var files = Directory.EnumerateFiles(dlg.SelectedPath).Where(ImageFileHelper.IsSupported).ToList();
        if (files.Count == 0)
        {
            MessageBox.Show("Seçilen klasörde desteklenen görüntü (jpg, png, bmp) bulunamadı.",
                "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        SetBusy(true, $"{files.Count} görüntü tahmin ediliyor...");
        try
        {
            _batchResults = await Task.Run(() =>
            {
                var list = new List<PredictionResult>();
                foreach (var f in files)
                {
                    try
                    {
                        var r = _classifier.Predict(f);
                        list.Add(r);
                        Log($"{Path.GetFileName(f)} -> {r.Label} (%{r.Confidence * 100:F2})");
                    }
                    catch (Exception ex)
                    {
                        list.Add(PredictionResult.Failed(f, ex.Message));
                        Log($"{Path.GetFileName(f)} -> HATA: {ex.Message}");
                    }
                }
                return list;
            });

            int ok = _batchResults.Count(r => r.IsSuccess);
            Log($"Toplu tahmin bitti: {ok} başarılı, {_batchResults.Count - ok} hatalı.");
            MessageBox.Show($"Toplu tahmin tamamlandı.\nBaşarılı: {ok}\nHatalı: {_batchResults.Count - ok}\n\n" +
                            "Sonuçları 'CSV'ye Kaydet' düğmesiyle kaydedebilirsiniz.",
                "Tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            ShowError("Toplu tahmin başarısız", ex);
        }
        finally
        {
            SetBusy(false, "Hazır.");
        }
    }

    private void OnExport()
    {
        if (_batchResults.Count == 0)
        {
            MessageBox.Show("Kaydedilecek sonuç yok. Önce toplu tahmin yapın.", "Bilgi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dlg = new SaveFileDialog { Filter = "CSV dosyası|*.csv", FileName = "tahmin_sonuclari.csv" };
        if (dlg.ShowDialog() != DialogResult.OK) return;

        try
        {
            ResultExporter.SaveCsv(dlg.FileName, _batchResults);
            Log($"Sonuçlar kaydedildi: {dlg.FileName}");
        }
        catch (Exception ex)
        {
            ShowError("Dosya kaydedilemedi", ex);
        }
    }

    // ---------------------------------------------------------------- Yardımcılar
    private void TryAutoLoadModel()
    {
        if (!File.Exists(_modelPath))
        {
            Log("Kayıtlı model yok. Başlamak için 'Veri Seti Seç ve Modeli Eğit' düğmesini kullanın.");
            return;
        }
        try
        {
            _classifier.LoadModel(_modelPath);
            Log($"Kayıtlı model yüklendi. Kategoriler: {string.Join(", ", _classifier.Labels)}");
        }
        catch (Exception ex)
        {
            Log($"Kayıtlı model yüklenemedi: {ex.Message}");
        }
        UpdateButtons();
    }

    private void ShowImage(string path)
    {
        // Dosyayı kilitlememek için akıştan okuyup kopyalıyoruz.
        using var fs = File.OpenRead(path);
        using var tmp = Image.FromStream(fs);
        var old = pictureBox.Image;
        pictureBox.Image = new Bitmap(tmp);
        old?.Dispose();
    }

    private void ShowResult(PredictionResult r)
    {
        lblResult.Text = $"Tahmin: {r.Label}";
        lblConfidence.Text = $"Güven skoru: %{r.Confidence * 100:F2}";

        lstScores.Items.Clear();
        foreach (var (label, score) in r.AllScores)
        {
            var item = new ListViewItem(label);
            item.SubItems.Add($"%{score * 100:F2}");
            if (label == r.Label) item.Font = new Font(lstScores.Font, FontStyle.Bold);
            lstScores.Items.Add(item);
        }
    }

    private void ResetResult()
    {
        lblResult.Text = "Tahmin: -";
        lblConfidence.Text = "Güven skoru: -";
        lstScores.Items.Clear();
    }

    private void SetBusy(bool busy, string status)
    {
        progress.Visible = busy;
        lblStatus.Text = status;
        UseWaitCursor = busy;
        if (busy)
        {
            foreach (var b in new[] { btnTrain, btnLoadModel, btnPredict, btnBatch, btnExport })
                b.Enabled = false;
        }
        else
        {
            btnTrain.Enabled = true;
            btnLoadModel.Enabled = true;
            UpdateButtons();
        }
    }

    private void UpdateButtons()
    {
        btnPredict.Enabled = _classifier.IsLoaded;
        btnBatch.Enabled = _classifier.IsLoaded;
        btnExport.Enabled = _batchResults.Count > 0;
    }

    private void ShowError(string title, Exception ex)
    {
        Log($"HATA: {title} - {ex.Message}");
        MessageBox.Show($"{ex.Message}", title, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private void Log(string message)
    {
        if (InvokeRequired)
        {
            BeginInvoke(() => Log(message));
            return;
        }
        txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
    }
}
