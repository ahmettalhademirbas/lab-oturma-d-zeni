using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using LabOturmaDuzeni.Models;
using LabOturmaDuzeni.Services;

namespace LabOturmaDuzeni.Forms
{
    public class ManageStudentsForm : Form
    {
        private readonly AppData _data;
        private Student _editingStudent;

        private DataGridView _grid;
        private Label _lblSummary;
        private TextBox _txtSchoolNo;
        private TextBox _txtFullName;
        private CheckBox _chkPresent;
        private Button _btnSaveSingle;
        private Button _btnCancelEdit;
        private TabControl _tabInput;
        private TextBox _txtBulkInput;
        private CheckBox _chkSkipDuplicates;

        public bool HasChanges { get; private set; }

        public ManageStudentsForm(AppData data)
        {
            _data = data;
            InitializeUi();
            RefreshGrid();
        }

        private void InitializeUi()
        {
            Text = "Öğrenci Yönetimi";
            AutoScaleMode = AutoScaleMode.Font;
            Size = new Size(940, 620);
            MinimumSize = new Size(760, 500);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            BackColor = Color.FromArgb(248, 250, 252);

            SplitContainer split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10)
            };
            Load += (s, e) =>
            {
                split.Panel1MinSize = 340;
                split.Panel2MinSize = 300;
                int desired = (int)(split.Width * 0.56);
                int maxAllowed = Math.Max(split.Panel1MinSize, split.Width - split.Panel2MinSize);
                split.SplitterDistance = Math.Max(split.Panel1MinSize, Math.Min(desired, maxAllowed));
            };

            // SOL PANEL: Öğrenci Listesi
            Panel leftPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 8, 0) };

            Label lblListTitle = new Label
            {
                Text = "Kayıtlı Öğrenciler (Devamsızlar dağıtımda masalara yerleştirilmez)",
                Dock = DockStyle.Top,
                AutoSize = true,
                Padding = new Padding(0, 0, 0, 6),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59)
            };
            leftPanel.SizeChanged += (s, e) =>
            {
                lblListTitle.MaximumSize = new Size(Math.Max(200, leftPanel.ClientSize.Width - 10), 0);
            };

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoGenerateColumns = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                MultiSelect = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            _grid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "ColPresent",
                HeaderText = "Mevcut",
                FillWeight = 16,
                ReadOnly = false
            });
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "ColNo",
                HeaderText = "Okul No",
                FillWeight = 22,
                ReadOnly = true
            });
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "ColName",
                HeaderText = "Ad Soyad",
                FillWeight = 44,
                ReadOnly = true
            });
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "ColStatus",
                HeaderText = "Durum",
                FillWeight = 18,
                ReadOnly = true
            });

            _grid.CurrentCellDirtyStateChanged += Grid_CurrentCellDirtyStateChanged;
            _grid.CellValueChanged += Grid_CellValueChanged;
            _grid.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && e.ColumnIndex != 0)
                {
                    StartEditingSelected();
                }
            };

            // Responsive buton şeridi: 4 sütunlu TableLayoutPanel (pencere daralsa da hiçbiri taşmaz)
            TableLayoutPanel leftActions = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 42,
                ColumnCount = 4,
                RowCount = 1,
                Padding = new Padding(0, 6, 0, 0),
                Margin = new Padding(0)
            };
            leftActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
            leftActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
            leftActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 23F));
            leftActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 23F));
            leftActions.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            Button btnAllPresent = CreateFillButton("Tümünü Mevcut Yap", Color.FromArgb(22, 163, 74));
            btnAllPresent.Click += BtnAllPresent_Click;

            Button btnEdit = CreateFillButton("Düzenle", Color.FromArgb(59, 130, 246));
            btnEdit.Click += (s, e) => StartEditingSelected();

            Button btnDelete = CreateFillButton("Seçiliyi Sil", Color.FromArgb(220, 38, 38));
            btnDelete.Click += BtnDeleteSelected_Click;

            Button btnDeleteAll = CreateFillButton("Tümünü Sil", Color.FromArgb(100, 116, 139));
            btnDeleteAll.Margin = new Padding(0);
            btnDeleteAll.Click += BtnDeleteAll_Click;

            leftActions.Controls.Add(btnAllPresent, 0, 0);
            leftActions.Controls.Add(btnEdit, 1, 0);
            leftActions.Controls.Add(btnDelete, 2, 0);
            leftActions.Controls.Add(btnDeleteAll, 3, 0);

            _lblSummary = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 24,
                AutoEllipsis = true,
                ForeColor = Color.FromArgb(71, 85, 105),
                TextAlign = ContentAlignment.MiddleLeft
            };

            leftPanel.Controls.Add(_grid);
            leftPanel.Controls.Add(_lblSummary);
            leftPanel.Controls.Add(leftActions);
            leftPanel.Controls.Add(lblListTitle);

            // SAĞ PANEL: Tekli Ekleme & Toplu Yapıştırma
            Panel rightPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 0, 0, 0) };

            _tabInput = new TabControl { Dock = DockStyle.Fill };

            // Sekme 1: Tekli Ekle / Düzenle (Tam responsive TableLayoutPanel)
            TabPage tabSingle = new TabPage("Tekli Ekle / Düzenle")
            {
                BackColor = Color.White,
                Padding = new Padding(12),
                AutoScroll = true
            };

            TableLayoutPanel singleLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 7,
                Padding = new Padding(0)
            };
            singleLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            Label lblNo = new Label
            {
                Text = "Okul No (Opsiyonel):",
                Dock = DockStyle.Fill,
                AutoSize = true,
                Margin = new Padding(0, 4, 0, 4)
            };

            _txtSchoolNo = new TextBox
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 10)
            };

            Label lblName = new Label
            {
                Text = "Ad Soyad (*):",
                Dock = DockStyle.Fill,
                AutoSize = true,
                Margin = new Padding(0, 4, 0, 4)
            };

            _txtFullName = new TextBox
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 10)
            };
            _txtFullName.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    SaveSingleStudent();
                }
            };

            _chkPresent = new CheckBox
            {
                Text = "Bugün derste (Mevcut)",
                Dock = DockStyle.Fill,
                AutoSize = true,
                Checked = true,
                Margin = new Padding(0, 2, 0, 12)
            };

            TableLayoutPanel singleButtons = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Height = 38,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 12)
            };
            singleButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F));
            singleButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            singleButtons.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            _btnSaveSingle = CreateFillButton("Öğrenci Ekle", Color.FromArgb(37, 99, 235));
            _btnSaveSingle.Click += (s, e) => SaveSingleStudent();

            _btnCancelEdit = CreateFillButton("İptal", Color.FromArgb(148, 163, 184));
            _btnCancelEdit.Margin = new Padding(0);
            _btnCancelEdit.Visible = false;
            _btnCancelEdit.Click += (s, e) => CancelEditMode();

            singleButtons.Controls.Add(_btnSaveSingle, 0, 0);
            singleButtons.Controls.Add(_btnCancelEdit, 1, 0);

            Label lblSingleHint = new Label
            {
                Text = "İpucu: Soldaki listeden bir satıra çift tıklayarak bilgileri düzenleyebilir, 'Mevcut' kutucuğunu kaldırarak öğrenciyi devamsız işaretleyebilirsiniz.",
                Dock = DockStyle.Fill,
                AutoSize = true,
                ForeColor = Color.FromArgb(100, 116, 139),
                Margin = new Padding(0, 4, 0, 0)
            };

            singleLayout.Controls.Add(lblNo, 0, 0);
            singleLayout.Controls.Add(_txtSchoolNo, 0, 1);
            singleLayout.Controls.Add(lblName, 0, 2);
            singleLayout.Controls.Add(_txtFullName, 0, 3);
            singleLayout.Controls.Add(_chkPresent, 0, 4);
            singleLayout.Controls.Add(singleButtons, 0, 5);
            singleLayout.Controls.Add(lblSingleHint, 0, 6);

            tabSingle.Controls.Add(singleLayout);
            tabSingle.SizeChanged += (s, e) =>
            {
                lblSingleHint.MaximumSize = new Size(Math.Max(180, tabSingle.ClientSize.Width - 28), 0);
            };

            // Sekme 2: Toplu Yapıştır (Tam responsive)
            TabPage tabBulk = new TabPage("Toplu Yapıştır")
            {
                BackColor = Color.White,
                Padding = new Padding(12)
            };

            Label lblBulkInfo = new Label
            {
                Text = "Excel / e-Okul veya metinden kopyaladığınız listeyi yapıştırın (her satıra bir öğrenci):\nÖrnek: 101 Ahmet Yılmaz  |  102 - Ayşe Demir  |  Mehmet Kaya",
                Dock = DockStyle.Top,
                AutoSize = true,
                Padding = new Padding(0, 0, 0, 8),
                ForeColor = Color.FromArgb(51, 65, 85)
            };
            tabBulk.SizeChanged += (s, e) =>
            {
                lblBulkInfo.MaximumSize = new Size(Math.Max(180, tabBulk.ClientSize.Width - 28), 0);
            };

            _txtBulkInput = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                AcceptsReturn = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Consolas", 9.5F)
            };

            TableLayoutPanel bulkBottom = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 2,
                Padding = new Padding(0, 8, 0, 0)
            };
            bulkBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64F));
            bulkBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36F));
            bulkBottom.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            bulkBottom.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));

            _chkSkipDuplicates = new CheckBox
            {
                Text = "Aynı öğrenci listede zaten varsa atla",
                Dock = DockStyle.Fill,
                AutoSize = true,
                Checked = true,
                Margin = new Padding(0, 0, 0, 6)
            };

            Button btnImport = CreateFillButton("Listeyi İçe Aktar", Color.FromArgb(22, 163, 74));
            btnImport.Click += BtnImportBulk_Click;

            Button btnClearBulk = CreateFillButton("Temizle", Color.FromArgb(148, 163, 184));
            btnClearBulk.Margin = new Padding(0);
            btnClearBulk.Click += (s, e) => _txtBulkInput.Clear();

            bulkBottom.Controls.Add(_chkSkipDuplicates, 0, 0);
            bulkBottom.SetColumnSpan(_chkSkipDuplicates, 2);
            bulkBottom.Controls.Add(btnImport, 0, 1);
            bulkBottom.Controls.Add(btnClearBulk, 1, 1);

            tabBulk.Controls.Add(_txtBulkInput);
            tabBulk.Controls.Add(bulkBottom);
            tabBulk.Controls.Add(lblBulkInfo);

            _tabInput.TabPages.Add(tabSingle);
            _tabInput.TabPages.Add(tabBulk);

            Panel closeBar = new Panel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(0, 8, 0, 0) };
            Button btnClose = new Button
            {
                Text = "Kapat",
                Dock = DockStyle.Right,
                Width = 110,
                BackColor = Color.FromArgb(51, 65, 85),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnClose.Click += (s, e) => Close();
            closeBar.Controls.Add(btnClose);

            rightPanel.Controls.Add(_tabInput);
            rightPanel.Controls.Add(closeBar);

            split.Panel1.Controls.Add(leftPanel);
            split.Panel2.Controls.Add(rightPanel);
            Controls.Add(split);
        }

        private void RefreshGrid()
        {
            _grid.CellValueChanged -= Grid_CellValueChanged;
            _grid.Rows.Clear();

            foreach (Student student in _data.Students)
            {
                int rowIndex = _grid.Rows.Add(
                    student.IsPresent,
                    student.SchoolNumber,
                    student.FullName,
                    student.IsPresent ? "Mevcut" : "Devamsız");

                DataGridViewRow row = _grid.Rows[rowIndex];
                row.Tag = student;
                ApplyRowStyle(row, student.IsPresent);
            }

            _grid.CellValueChanged += Grid_CellValueChanged;
            UpdateSummary();
        }

        private static void ApplyRowStyle(DataGridViewRow row, bool isPresent)
        {
            if (isPresent)
            {
                row.DefaultCellStyle.BackColor = Color.White;
                row.DefaultCellStyle.ForeColor = Color.FromArgb(15, 23, 42);
                row.Cells["ColStatus"].Style.ForeColor = Color.FromArgb(22, 163, 74);
            }
            else
            {
                row.DefaultCellStyle.BackColor = Color.FromArgb(254, 242, 242);
                row.DefaultCellStyle.ForeColor = Color.FromArgb(153, 27, 27);
                row.Cells["ColStatus"].Style.ForeColor = Color.FromArgb(220, 38, 38);
            }
        }

        private void UpdateSummary()
        {
            int total = _data.Students.Count;
            int present = _data.Students.Count(s => s.IsPresent);
            int absent = total - present;
            _lblSummary.Text = string.Format("Toplam: {0} öğrenci  |  Mevcut: {1}  |  Devamsız: {2}", total, present, absent);
        }

        private void Grid_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            if (_grid.IsCurrentCellDirty && _grid.CurrentCell is DataGridViewCheckBoxCell)
            {
                _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }

        private void Grid_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != 0)
            {
                return;
            }

            DataGridViewRow row = _grid.Rows[e.RowIndex];
            Student student = row.Tag as Student;
            if (student == null)
            {
                return;
            }

            bool isPresent = Convert.ToBoolean(row.Cells[0].Value);
            student.IsPresent = isPresent;

            if (!isPresent)
            {
                UnassignStudentFromDesks(student.Id);
            }

            row.Cells["ColStatus"].Value = isPresent ? "Mevcut" : "Devamsız";
            ApplyRowStyle(row, isPresent);
            HasChanges = true;
            UpdateSummary();
        }

        private void SaveSingleStudent()
        {
            string fullName = _txtFullName.Text.Trim();
            string schoolNo = _txtSchoolNo.Text.Trim();

            if (string.IsNullOrWhiteSpace(fullName))
            {
                MessageBox.Show("Lütfen öğrencinin adını ve soyadını girin.", "Eksik Bilgi",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _txtFullName.Focus();
                return;
            }

            if (_editingStudent != null)
            {
                _editingStudent.SchoolNumber = schoolNo;
                _editingStudent.FullName = fullName;
                _editingStudent.IsPresent = _chkPresent.Checked;

                if (!_editingStudent.IsPresent)
                {
                    UnassignStudentFromDesks(_editingStudent.Id);
                }

                CancelEditMode();
            }
            else
            {
                _data.Students.Add(new Student
                {
                    SchoolNumber = schoolNo,
                    FullName = fullName,
                    IsPresent = _chkPresent.Checked
                });

                _txtSchoolNo.Clear();
                _txtFullName.Clear();
                _chkPresent.Checked = true;
                _txtFullName.Focus();
            }

            HasChanges = true;
            RefreshGrid();
        }

        private void StartEditingSelected()
        {
            Student selected = GetSelectedStudent();
            if (selected == null)
            {
                MessageBox.Show("Lütfen düzenlemek için listeden bir öğrenci seçin.", "Seçim Yok",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _editingStudent = selected;
            _txtSchoolNo.Text = selected.SchoolNumber;
            _txtFullName.Text = selected.FullName;
            _chkPresent.Checked = selected.IsPresent;
            _btnSaveSingle.Text = "Güncelle";
            _btnCancelEdit.Visible = true;
            _tabInput.SelectedIndex = 0;
            _txtFullName.Focus();
        }

        private void CancelEditMode()
        {
            _editingStudent = null;
            _txtSchoolNo.Clear();
            _txtFullName.Clear();
            _chkPresent.Checked = true;
            _btnSaveSingle.Text = "Öğrenci Ekle";
            _btnCancelEdit.Visible = false;
        }

        private void BtnImportBulk_Click(object sender, EventArgs e)
        {
            List<Student> parsed = BulkStudentParser.Parse(_txtBulkInput.Text);
            if (parsed.Count == 0)
            {
                MessageBox.Show("İçe aktarılacak geçerli bir öğrenci satırı bulunamadı.", "Uyarı",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int addedCount = 0;
            int skippedCount = 0;

            foreach (Student item in parsed)
            {
                bool exists = _chkSkipDuplicates.Checked && _data.Students.Any(s =>
                    (!string.IsNullOrEmpty(item.SchoolNumber) &&
                     string.Equals(s.SchoolNumber, item.SchoolNumber, StringComparison.OrdinalIgnoreCase)) ||
                    string.Equals(s.FullName, item.FullName, StringComparison.CurrentCultureIgnoreCase));

                if (exists)
                {
                    skippedCount++;
                    continue;
                }

                _data.Students.Add(item);
                addedCount++;
            }

            if (addedCount > 0)
            {
                HasChanges = true;
                RefreshGrid();
                _txtBulkInput.Clear();
            }

            string msg = addedCount + " öğrenci eklendi.";
            if (skippedCount > 0)
            {
                msg += "\n" + skippedCount + " öğrenci zaten listede olduğu için atlandı.";
            }

            MessageBox.Show(msg, "Toplu İçe Aktarma", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnAllPresent_Click(object sender, EventArgs e)
        {
            if (_data.Students.Count == 0)
            {
                return;
            }

            foreach (Student student in _data.Students)
            {
                student.IsPresent = true;
            }

            HasChanges = true;
            RefreshGrid();
        }

        private void BtnDeleteSelected_Click(object sender, EventArgs e)
        {
            Student selected = GetSelectedStudent();
            if (selected == null)
            {
                MessageBox.Show("Lütfen silmek için listeden bir öğrenci seçin.", "Seçim Yok",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult confirm = MessageBox.Show(
                string.Format("'{0}' adlı öğrenciyi silmek istediğinize emin misiniz?", selected.DisplayLabel),
                "Öğrenci Sil",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes)
            {
                return;
            }

            if (_editingStudent == selected)
            {
                CancelEditMode();
            }

            UnassignStudentFromDesks(selected.Id);
            _data.Students.Remove(selected);
            HasChanges = true;
            RefreshGrid();
        }

        private void BtnDeleteAll_Click(object sender, EventArgs e)
        {
            if (_data.Students.Count == 0)
            {
                return;
            }

            DialogResult confirm = MessageBox.Show(
                "Listedeki TÜM öğrenciler silinecek ve masalar boşaltılacaktır. Devam etmek istiyor musunuz?",
                "Tüm Öğrencileri Sil",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes)
            {
                return;
            }

            CancelEditMode();
            _data.Students.Clear();
            foreach (Desk desk in _data.Desks)
            {
                desk.AssignedStudentId = null;
                desk.LastStudentId = null;
            }

            HasChanges = true;
            RefreshGrid();
        }

        private void UnassignStudentFromDesks(string studentId)
        {
            foreach (Desk desk in _data.Desks)
            {
                if (string.Equals(desk.AssignedStudentId, studentId, StringComparison.Ordinal))
                {
                    desk.AssignedStudentId = null;
                }
            }
        }

        private Student GetSelectedStudent()
        {
            if (_grid.SelectedRows.Count == 0)
            {
                return null;
            }

            return _grid.SelectedRows[0].Tag as Student;
        }

        private static Button CreateFillButton(string text, Color backColor)
        {
            return new Button
            {
                Text = text,
                Dock = DockStyle.Fill,
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 6, 0)
            };
        }
    }
}
