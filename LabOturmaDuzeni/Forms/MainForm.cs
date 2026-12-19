using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using LabOturmaDuzeni.Controls;
using LabOturmaDuzeni.Models;
using LabOturmaDuzeni.Services;

namespace LabOturmaDuzeni.Forms
{
    public class MainForm : Form
    {
        private readonly JsonDataService _dataService;
        private readonly ShuffleService _shuffleService;
        private AppData _data;
        private Desk _selectedDeskForSwap;

        private Panel _deskScrollHost;
        private TableLayoutPanel _deskGrid;
        private ComboBox _cmbColumns;
        private Label _lblSwapHint;
        private Label _lblUnassignedTitle;
        private ListBox _lstUnassigned;
        private Label _lblAbsentTitle;
        private ListBox _lstAbsent;
        private ToolStripStatusLabel _statusCounts;
        private ToolStripStatusLabel _statusMessage;

        public MainForm()
            : this(new JsonDataService())
        {
        }

        public MainForm(JsonDataService dataService)
        {
            _dataService = dataService;
            _shuffleService = new ShuffleService();
            _data = _dataService.Load();

            InitializeUi();
            RenderAll();
        }

        private void InitializeUi()
        {
            Text = "Bilgisayar Laboratuvarı Oturma Düzeni";
            AutoScaleMode = AutoScaleMode.Font;
            Size = new Size(1180, 740);
            MinimumSize = new Size(860, 560);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            BackColor = Color.FromArgb(241, 245, 249);

            // ÜST ARAÇ ÇUBUĞU (pencere daraldığında butonlar otomatik alt satıra sarar, gereksiz boşluk bırakmaz)
            Panel topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 62,
                BackColor = Color.White,
                Padding = new Padding(12, 10, 12, 8)
            };
            topBar.Paint += (s, e) =>
            {
                using (Pen pen = new Pen(Color.FromArgb(226, 232, 240)))
                {
                    e.Graphics.DrawLine(pen, 0, topBar.Height - 1, topBar.Width, topBar.Height - 1);
                }
            };

            FlowLayoutPanel leftButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = true,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            Button btnShuffle = CreateToolbarButton("Rastgele Yerleştir", Color.FromArgb(37, 99, 235), true);
            btnShuffle.Click += BtnShuffle_Click;

            Button btnStudents = CreateToolbarButton("Öğrenci Yönetimi", Color.FromArgb(15, 118, 110), false);
            btnStudents.Click += BtnStudents_Click;

            Button btnDesks = CreateToolbarButton("Masa Yönetimi", Color.FromArgb(71, 85, 105), false);
            btnDesks.Click += BtnDesks_Click;

            Button btnClear = CreateToolbarButton("Düzeni Temizle", Color.FromArgb(217, 119, 6), false);
            btnClear.Click += BtnClear_Click;

            Button btnSave = CreateToolbarButton("Düzeni Kaydet", Color.FromArgb(22, 163, 74), false);
            btnSave.Click += BtnSave_Click;

            leftButtons.Controls.AddRange(new Control[]
            {
                btnShuffle, btnStudents, btnDesks, btnClear, btnSave
            });

            Panel rightControls = new Panel
            {
                Dock = DockStyle.Right,
                Width = 128,
                Margin = new Padding(0)
            };

            Label lblCols = new Label
            {
                Text = "Sütun:",
                Left = 6,
                Top = 10,
                AutoSize = true,
                ForeColor = Color.FromArgb(51, 65, 85)
            };

            _cmbColumns = new ComboBox
            {
                Left = 58,
                Top = 7,
                Width = 64,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbColumns.Items.AddRange(new object[] { 3, 4, 5, 6 });
            int colIndex = _cmbColumns.Items.IndexOf(_data.GridColumns);
            _cmbColumns.SelectedIndex = colIndex >= 0 ? colIndex : 1;
            _cmbColumns.SelectedIndexChanged += (s, e) =>
            {
                if (_cmbColumns.SelectedItem is int)
                {
                    _data.GridColumns = (int)_cmbColumns.SelectedItem;
                    SaveDataQuietly("Sütun düzeni güncellendi.");
                    RenderDeskGrid();
                }
            };

            rightControls.Controls.Add(lblCols);
            rightControls.Controls.Add(_cmbColumns);

            topBar.Controls.Add(leftButtons);
            topBar.Controls.Add(rightControls);

            EventHandler syncTopBarHeight = (s, e) =>
            {
                int availW = Math.Max(150, topBar.ClientSize.Width - rightControls.Width - topBar.Padding.Horizontal);
                Size pref = leftButtons.GetPreferredSize(new Size(availW, 0));
                int targetH = Math.Max(60, pref.Height + topBar.Padding.Vertical);
                if (topBar.Height != targetH)
                {
                    topBar.Height = targetH;
                }
            };
            topBar.SizeChanged += syncTopBarHeight;
            Shown += syncTopBarHeight;

            // SAĞ BİLGİ PANELİ (pencere yüksekliğine göre orantılı boyutlanır)
            Panel sidePanel = new Panel
            {
                Dock = DockStyle.Right,
                Width = 275,
                BackColor = Color.White,
                Padding = new Padding(12)
            };
            sidePanel.Paint += (s, e) =>
            {
                using (Pen pen = new Pen(Color.FromArgb(226, 232, 240)))
                {
                    e.Graphics.DrawLine(pen, 0, 0, 0, sidePanel.Height);
                }
            };

            TableLayoutPanel sideLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            sideLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            sideLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 58F));
            sideLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 42F));

            Panel unassignedHost = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 0, 0, 10),
                Margin = new Padding(0)
            };

            _lblUnassignedTitle = new Label
            {
                Text = "Açıkta Kalan Öğrenciler (0)",
                Dock = DockStyle.Top,
                Height = 26,
                AutoEllipsis = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 83, 9),
                TextAlign = ContentAlignment.MiddleLeft
            };

            _lstUnassigned = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                IntegralHeight = false,
                BackColor = Color.FromArgb(255, 251, 235)
            };

            Button btnAssignSelected = new Button
            {
                Text = "Seçili Öğrenciyi Masaya Ata",
                Dock = DockStyle.Bottom,
                Height = 36,
                BackColor = Color.FromArgb(217, 119, 6),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnAssignSelected.Click += BtnAssignUnassigned_Click;

            unassignedHost.Controls.Add(_lstUnassigned);
            unassignedHost.Controls.Add(btnAssignSelected);
            unassignedHost.Controls.Add(_lblUnassignedTitle);

            Panel absentHost = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0)
            };

            _lblAbsentTitle = new Label
            {
                Text = "Devamsız Öğrenciler (0)",
                Dock = DockStyle.Top,
                Height = 26,
                AutoEllipsis = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(185, 28, 28),
                TextAlign = ContentAlignment.MiddleLeft
            };

            _lstAbsent = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                IntegralHeight = false,
                BackColor = Color.FromArgb(254, 242, 242),
                ForeColor = Color.FromArgb(153, 27, 27)
            };

            Label lblAbsentNote = new Label
            {
                Text = "Devamsız öğrenciler rastgele dağıtımda masalara yerleştirilmez.",
                Dock = DockStyle.Bottom,
                Height = 34,
                Font = new Font("Segoe UI", 8F, FontStyle.Italic),
                ForeColor = Color.FromArgb(100, 116, 139),
                TextAlign = ContentAlignment.MiddleLeft
            };

            absentHost.Controls.Add(_lstAbsent);
            absentHost.Controls.Add(lblAbsentNote);
            absentHost.Controls.Add(_lblAbsentTitle);

            sideLayout.Controls.Add(unassignedHost, 0, 0);
            sideLayout.Controls.Add(absentHost, 0, 1);
            sidePanel.Controls.Add(sideLayout);

            // ORTA ALAN (Laboratuvar Planı)
            Panel centerContainer = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12, 8, 12, 8)
            };

            _lblSwapHint = new Label
            {
                Text = "İpucu: İki masaya sırayla tıklayarak öğrencilerin yerini değiştirebilir, masaya sağ tıklayarak boşaltabilir veya arızalı yapabilirsiniz.",
                Dock = DockStyle.Top,
                AutoSize = true,
                MaximumSize = new Size(800, 0),
                Padding = new Padding(0, 0, 0, 6),
                ForeColor = Color.FromArgb(71, 85, 105)
            };
            centerContainer.SizeChanged += (s, e) =>
            {
                _lblSwapHint.MaximumSize = new Size(Math.Max(200, centerContainer.ClientSize.Width - 24), 0);
            };

            _deskScrollHost = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.FromArgb(241, 245, 249)
            };

            _deskGrid = new TableLayoutPanel
            {
                AutoSize = false,
                Location = new Point(0, 0),
                Padding = new Padding(4),
                BackColor = Color.FromArgb(241, 245, 249)
            };

            _deskScrollHost.Controls.Add(_deskGrid);
            _deskScrollHost.ClientSizeChanged += (s, e) => SyncDeskGridWidth();

            centerContainer.Controls.Add(_deskScrollHost);
            centerContainer.Controls.Add(_lblSwapHint);

            // ALT DURUM ÇUBUĞU
            StatusStrip statusStrip = new StatusStrip
            {
                BackColor = Color.White,
                SizingGrip = false
            };

            _statusCounts = new ToolStripStatusLabel
            {
                Spring = true,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.FromArgb(30, 41, 59)
            };

            _statusMessage = new ToolStripStatusLabel
            {
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.FromArgb(22, 163, 74)
            };

            statusStrip.Items.Add(_statusCounts);
            statusStrip.Items.Add(_statusMessage);

            Controls.Add(centerContainer);
            Controls.Add(sidePanel);
            Controls.Add(topBar);
            Controls.Add(statusStrip);
        }

        private void SyncDeskGridWidth()
        {
            if (_deskScrollHost == null || _deskGrid == null)
            {
                return;
            }

            int availableWidth = Math.Max(200, _deskScrollHost.ClientSize.Width - 2);
            int targetHeight = Math.Max(136, _deskGrid.RowCount * 124 + 12);
            _deskGrid.Size = new Size(availableWidth, targetHeight);
        }

        private void RenderAll()
        {
            JsonDataService.NormalizeData(_data);
            RenderDeskGrid();
            RenderSideLists();
            UpdateStatusBar();
        }

        private void RenderDeskGrid()
        {
            _deskGrid.SuspendLayout();
            _deskGrid.Controls.Clear();
            _deskGrid.ColumnStyles.Clear();
            _deskGrid.RowStyles.Clear();

            int columns = Math.Max(2, _data.GridColumns);
            List<Desk> orderedDesks = _data.Desks.OrderBy(d => d.Order).ToList();
            int rows = (int)Math.Ceiling(orderedDesks.Count / (double)columns);
            if (rows < 1)
            {
                rows = 1;
            }

            _deskGrid.ColumnCount = columns;
            _deskGrid.RowCount = rows;

            float colPercent = 100F / columns;
            for (int c = 0; c < columns; c++)
            {
                _deskGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, colPercent));
            }

            for (int r = 0; r < rows; r++)
            {
                _deskGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 124F));
            }

            Dictionary<string, Student> studentMap = _data.Students.ToDictionary(s => s.Id, s => s);

            for (int i = 0; i < orderedDesks.Count; i++)
            {
                Desk desk = orderedDesks[i];
                Student seated = null;
                if (desk.IsActive && !string.IsNullOrEmpty(desk.AssignedStudentId))
                {
                    studentMap.TryGetValue(desk.AssignedStudentId, out seated);
                }

                DeskCardControl card = new DeskCardControl
                {
                    Dock = DockStyle.Fill
                };
                card.Bind(desk, seated, _selectedDeskForSwap == desk);
                card.CardClicked += DeskCard_Clicked;
                card.ClearDeskRequested += DeskCard_ClearRequested;
                card.ToggleActiveRequested += DeskCard_ToggleActiveRequested;

                int row = i / columns;
                int col = i % columns;
                _deskGrid.Controls.Add(card, col, row);
            }

            _deskGrid.ResumeLayout(true);
            SyncDeskGridWidth();
        }

        private void RenderSideLists()
        {
            List<Student> unassigned = ShuffleService.GetUnassignedPresentStudents(_data);
            _lblUnassignedTitle.Text = string.Format("Açıkta Kalan Öğrenciler ({0})", unassigned.Count);
            _lstUnassigned.BeginUpdate();
            _lstUnassigned.Items.Clear();
            foreach (Student s in unassigned)
            {
                _lstUnassigned.Items.Add(s);
            }
            _lstUnassigned.EndUpdate();

            List<Student> absent = _data.Students.Where(s => !s.IsPresent).ToList();
            _lblAbsentTitle.Text = string.Format("Devamsız Öğrenciler ({0})", absent.Count);
            _lstAbsent.BeginUpdate();
            _lstAbsent.Items.Clear();
            foreach (Student s in absent)
            {
                _lstAbsent.Items.Add(s);
            }
            _lstAbsent.EndUpdate();
        }

        private void UpdateStatusBar()
        {
            int totalStudents = _data.Students.Count;
            int presentStudents = _data.Students.Count(s => s.IsPresent);
            int absentStudents = totalStudents - presentStudents;

            int totalDesks = _data.Desks.Count;
            int activeDesks = _data.Desks.Count(d => d.IsActive);
            int occupiedDesks = _data.Desks.Count(d => d.IsActive && !string.IsNullOrEmpty(d.AssignedStudentId));
            int emptyActiveDesks = activeDesks - occupiedDesks;
            int unassignedCount = ShuffleService.GetUnassignedPresentStudents(_data).Count;

            _statusCounts.Text = string.Format(
                "Öğrenci: {0} (Mevcut: {1}, Devamsız: {2})  |  Masa: {3}/{4} Aktif  |  Boş: {5}  |  Açıkta: {6}",
                totalStudents, presentStudents, absentStudents, activeDesks, totalDesks, emptyActiveDesks, unassignedCount);
        }

        public ShuffleResult RunShuffleProgrammatically()
        {
            ShuffleResult result = _shuffleService.Shuffle(_data);
            SaveDataQuietly("Rastgele yerleştirme yapıldı ve kaydedildi.");
            RenderAll();
            return result;
        }

        private void BtnShuffle_Click(object sender, EventArgs e)
        {
            _selectedDeskForSwap = null;
            UpdateSwapHint();

            int presentCount = _data.Students.Count(s => s.IsPresent);
            int activeDeskCount = _data.Desks.Count(d => d.IsActive);

            if (_data.Students.Count == 0)
            {
                MessageBox.Show(
                    "Kayıtlı öğrenci bulunmuyor. Önce 'Öğrenci Yönetimi' ekranından öğrenci ekleyin.",
                    "Öğrenci Yok",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            if (presentCount == 0)
            {
                MessageBox.Show(
                    "Tüm öğrenciler devamsız işaretli olduğu için dağıtım yapılamadı.",
                    "Mevcut Öğrenci Yok",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (activeDeskCount == 0)
            {
                MessageBox.Show(
                    "Aktif masa bulunmuyor. Lütfen 'Masa Yönetimi' ekranından masa ekleyin veya arızalı masaları aktif edin.",
                    "Aktif Masa Yok",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            ShuffleResult result = RunShuffleProgrammatically();

            if (result.UnassignedPresentStudents.Count > 0)
            {
                MessageBox.Show(
                    string.Format(
                        "Aktif masa sayısı ({0}) mevcut öğrenci sayısından ({1}) az olduğu için {2} öğrenci açıkta kaldı.\nAçıkta kalan öğrenciler sağ panelde listelenmiştir.",
                        activeDeskCount, presentCount, result.UnassignedPresentStudents.Count),
                    "Bazı Öğrenciler Açıkta Kaldı",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }

        private void BtnStudents_Click(object sender, EventArgs e)
        {
            _selectedDeskForSwap = null;
            UpdateSwapHint();

            using (ManageStudentsForm form = new ManageStudentsForm(_data))
            {
                form.ShowDialog(this);
                if (form.HasChanges)
                {
                    SaveDataQuietly("Öğrenci listesi güncellendi.");
                    RenderAll();
                }
            }
        }

        private void BtnDesks_Click(object sender, EventArgs e)
        {
            _selectedDeskForSwap = null;
            UpdateSwapHint();

            using (ManageDesksForm form = new ManageDesksForm(_data))
            {
                form.ShowDialog(this);
                if (form.HasChanges)
                {
                    SaveDataQuietly("Masa listesi güncellendi.");
                    RenderAll();
                }
            }
        }

        private void BtnClear_Click(object sender, EventArgs e)
        {
            bool anyAssigned = _data.Desks.Any(d => !string.IsNullOrEmpty(d.AssignedStudentId));
            if (!anyAssigned)
            {
                return;
            }

            DialogResult confirm = MessageBox.Show(
                "Tüm masalardaki mevcut öğrenci yerleşimi temizlenecektir (öğrenci kayıtları silinmez). Devam edilsin mi?",
                "Düzeni Temizle",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes)
            {
                return;
            }

            _selectedDeskForSwap = null;
            UpdateSwapHint();

            foreach (Desk desk in _data.Desks)
            {
                desk.AssignedStudentId = null;
            }

            SaveDataQuietly("Oturma düzeni temizlendi.");
            RenderAll();
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            try
            {
                _dataService.Save(_data);
                _statusMessage.Text = "Kaydedildi (" + DateTime.Now.ToString("HH:mm:ss") + ")";
                MessageBox.Show(
                    "Oturma düzeni ve veriler kaydedildi.\nKonum: " + _dataService.DataFilePath,
                    "Kaydedildi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kayıt sırasında hata oluştu:\n" + ex.Message, "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DeskCard_Clicked(object sender, Desk clickedDesk)
        {
            if (!clickedDesk.IsActive)
            {
                MessageBox.Show(
                    clickedDesk.Name + " şu anda 'Arızalı' durumda. Aktif etmek için sağ tıklayın veya Masa Yönetimi ekranını kullanın.",
                    "Arızalı Masa",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            if (_selectedDeskForSwap == null)
            {
                _selectedDeskForSwap = clickedDesk;
                UpdateSwapHint();
                RenderDeskGrid();
                return;
            }

            if (_selectedDeskForSwap == clickedDesk)
            {
                _selectedDeskForSwap = null;
                UpdateSwapHint();
                RenderDeskGrid();
                return;
            }

            string tempStudentId = _selectedDeskForSwap.AssignedStudentId;
            _selectedDeskForSwap.AssignedStudentId = clickedDesk.AssignedStudentId;
            clickedDesk.AssignedStudentId = tempStudentId;

            string msg = _selectedDeskForSwap.Name + " ve " + clickedDesk.Name + " yer değiştirildi.";
            _selectedDeskForSwap = null;
            UpdateSwapHint();
            SaveDataQuietly(msg);
            RenderAll();
        }

        private void DeskCard_ClearRequested(object sender, Desk desk)
        {
            if (string.IsNullOrEmpty(desk.AssignedStudentId))
            {
                return;
            }

            desk.AssignedStudentId = null;
            _selectedDeskForSwap = null;
            UpdateSwapHint();
            SaveDataQuietly(desk.Name + " boşaltıldı.");
            RenderAll();
        }

        private void DeskCard_ToggleActiveRequested(object sender, Desk desk)
        {
            desk.IsActive = !desk.IsActive;
            if (!desk.IsActive)
            {
                desk.AssignedStudentId = null;
            }

            if (_selectedDeskForSwap == desk)
            {
                _selectedDeskForSwap = null;
            }

            UpdateSwapHint();
            SaveDataQuietly(desk.Name + (desk.IsActive ? " aktif edildi." : " arızalı olarak işaretlendi."));
            RenderAll();
        }

        private void BtnAssignUnassigned_Click(object sender, EventArgs e)
        {
            Student selectedStudent = _lstUnassigned.SelectedItem as Student;
            if (selectedStudent == null)
            {
                MessageBox.Show("Lütfen önce sağdaki 'Açıkta Kalan Öğrenciler' listesinden bir öğrenci seçin.", "Seçim Yok",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (_selectedDeskForSwap == null || !_selectedDeskForSwap.IsActive)
            {
                MessageBox.Show("Lütfen öğrenciyi oturtmak istediğiniz aktif bir masaya tıklayarak masayı seçin.", "Masa Seçilmedi",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _selectedDeskForSwap.AssignedStudentId = selectedStudent.Id;
            string deskName = _selectedDeskForSwap.Name;
            _selectedDeskForSwap = null;
            UpdateSwapHint();
            SaveDataQuietly(selectedStudent.FullName + " -> " + deskName + " atandı.");
            RenderAll();
        }

        private void UpdateSwapHint()
        {
            if (_selectedDeskForSwap != null)
            {
                _lblSwapHint.Text = "Seçili Masa: " + _selectedDeskForSwap.Name +
                    " — Yer değiştirmek için başka bir masaya tıklayın veya sağdan açıkta kalan öğrenci atayın (iptal için aynı masaya tekrar tıklayın).";
                _lblSwapHint.ForeColor = Color.FromArgb(180, 83, 9);
            }
            else
            {
                _lblSwapHint.Text = "İpucu: İki masaya sırayla tıklayarak öğrencilerin yerini değiştirebilir, masaya sağ tıklayarak boşaltabilir veya arızalı yapabilirsiniz.";
                _lblSwapHint.ForeColor = Color.FromArgb(71, 85, 105);
            }
        }

        private void SaveDataQuietly(string statusText)
        {
            try
            {
                _dataService.Save(_data);
                _statusMessage.Text = statusText + " (" + DateTime.Now.ToString("HH:mm:ss") + ")";
            }
            catch (Exception ex)
            {
                _statusMessage.Text = "Kayıt hatası: " + ex.Message;
            }
        }

        private static Button CreateToolbarButton(string text, Color backColor, bool bold)
        {
            return new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(118, 38),
                Padding = new Padding(12, 4, 12, 4),
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, bold ? FontStyle.Bold : FontStyle.Regular),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 8, 4)
            };
        }
    }
}
