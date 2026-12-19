using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using LabOturmaDuzeni.Models;
using LabOturmaDuzeni.Services;

namespace LabOturmaDuzeni.Forms
{
    public class ManageDesksForm : Form
    {
        private readonly AppData _data;
        private DataGridView _grid;
        private TextBox _txtDeskName;
        private Label _lblSummary;

        public bool HasChanges { get; private set; }

        public ManageDesksForm(AppData data)
        {
            _data = data;
            InitializeUi();
            RefreshGrid();
        }

        private void InitializeUi()
        {
            Text = "Masa Yönetimi";
            AutoScaleMode = AutoScaleMode.Font;
            Size = new Size(800, 580);
            MinimumSize = new Size(660, 460);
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
                split.Panel1MinSize = 300;
                split.Panel2MinSize = 250;
                int desired = (int)(split.Width * 0.58);
                int maxAllowed = Math.Max(split.Panel1MinSize, split.Width - split.Panel2MinSize);
                split.SplitterDistance = Math.Max(split.Panel1MinSize, Math.Min(desired, maxAllowed));
            };

            // SOL PANEL: Masa Listesi
            Panel leftPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 8, 0) };

            Label lblTitle = new Label
            {
                Text = "Laboratuvar Masaları",
                Dock = DockStyle.Top,
                Height = 28,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                TextAlign = ContentAlignment.MiddleLeft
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
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "ColName",
                HeaderText = "Masa Adı",
                FillWeight = 32
            });
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "ColStatus",
                HeaderText = "Durum",
                FillWeight = 24
            });
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "ColStudent",
                HeaderText = "Oturan Öğrenci",
                FillWeight = 44
            });

            _grid.SelectionChanged += (s, e) =>
            {
                Desk selected = GetSelectedDesk();
                if (selected != null)
                {
                    _txtDeskName.Text = selected.Name;
                }
            };

            _lblSummary = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 26,
                AutoEllipsis = true,
                ForeColor = Color.FromArgb(71, 85, 105),
                TextAlign = ContentAlignment.MiddleLeft
            };

            leftPanel.Controls.Add(_grid);
            leftPanel.Controls.Add(_lblSummary);
            leftPanel.Controls.Add(lblTitle);

            // SAĞ PANEL: Tamamen responsive + AutoScroll'lu işlem paneli + alta sabit Kapat butonu
            Panel rightContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(12)
            };

            Panel actionsScrollHost = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.White
            };

            TableLayoutPanel actionsLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 9,
                Padding = new Padding(0, 0, 4, 8),
                Margin = new Padding(0)
            };
            actionsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            Label lblDeskName = new Label
            {
                Text = "Masa Adı (Yeni ekleme veya yeniden adlandırma):",
                Dock = DockStyle.Fill,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 6)
            };

            _txtDeskName = new TextBox
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 10)
            };

            Button btnAddNamed = CreateResponsiveActionButton("Yeni Masa Ekle", Color.FromArgb(22, 163, 74));
            btnAddNamed.Click += BtnAddNamed_Click;

            Button btnAddFive = CreateResponsiveActionButton("Hızlı +5 Masa Ekle", Color.FromArgb(16, 185, 129));
            btnAddFive.Click += (s, e) => AddMultipleDesks(5);

            Button btnRename = CreateResponsiveActionButton("Seçili Masanın Adını Değiştir", Color.FromArgb(59, 130, 246));
            btnRename.Margin = new Padding(0, 10, 0, 6);
            btnRename.Click += BtnRename_Click;

            Button btnToggleActive = CreateResponsiveActionButton("Arızalı Yap / Aktif Et", Color.FromArgb(217, 119, 6));
            btnToggleActive.Click += BtnToggleActive_Click;

            Button btnDeleteDesk = CreateResponsiveActionButton("Seçili Masayı Sil", Color.FromArgb(220, 38, 38));
            btnDeleteDesk.Click += BtnDeleteDesk_Click;

            Button btnReset20 = CreateResponsiveActionButton("Varsayılan 20 Masaya Sıfırla", Color.FromArgb(100, 116, 139));
            btnReset20.Margin = new Padding(0, 10, 0, 8);
            btnReset20.Click += BtnReset20_Click;

            Label lblNote = new Label
            {
                Text = "Not: Bir masayı 'Arızalı' yaptığınızda numara düzeni bozulmaz; dağıtımda bu masaya öğrenci yerleştirilmez.",
                Dock = DockStyle.Fill,
                AutoSize = true,
                ForeColor = Color.FromArgb(100, 116, 139),
                Margin = new Padding(0, 2, 0, 4)
            };

            actionsLayout.Controls.Add(lblDeskName, 0, 0);
            actionsLayout.Controls.Add(_txtDeskName, 0, 1);
            actionsLayout.Controls.Add(btnAddNamed, 0, 2);
            actionsLayout.Controls.Add(btnAddFive, 0, 3);
            actionsLayout.Controls.Add(btnRename, 0, 4);
            actionsLayout.Controls.Add(btnToggleActive, 0, 5);
            actionsLayout.Controls.Add(btnDeleteDesk, 0, 6);
            actionsLayout.Controls.Add(btnReset20, 0, 7);
            actionsLayout.Controls.Add(lblNote, 0, 8);

            actionsScrollHost.Controls.Add(actionsLayout);
            actionsScrollHost.ClientSizeChanged += (s, e) =>
            {
                int wrapWidth = Math.Max(160, actionsScrollHost.ClientSize.Width - 12);
                lblDeskName.MaximumSize = new Size(wrapWidth, 0);
                lblNote.MaximumSize = new Size(wrapWidth, 0);
            };

            Panel closeFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 44,
                Padding = new Padding(0, 8, 0, 0),
                BackColor = Color.White
            };

            Button btnClose = new Button
            {
                Text = "Kapat",
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(51, 65, 85),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnClose.Click += (s, e) => Close();
            closeFooter.Controls.Add(btnClose);

            rightContainer.Controls.Add(actionsScrollHost);
            rightContainer.Controls.Add(closeFooter);

            split.Panel1.Controls.Add(leftPanel);
            split.Panel2.Controls.Add(rightContainer);
            Controls.Add(split);
        }

        private void RefreshGrid()
        {
            Dictionary<string, Student> studentMap = _data.Students.ToDictionary(s => s.Id, s => s);
            _grid.Rows.Clear();

            foreach (Desk desk in _data.Desks.OrderBy(d => d.Order))
            {
                string studentText = "Boş";
                if (!desk.IsActive)
                {
                    studentText = "-";
                }
                else if (!string.IsNullOrEmpty(desk.AssignedStudentId) &&
                         studentMap.ContainsKey(desk.AssignedStudentId))
                {
                    studentText = studentMap[desk.AssignedStudentId].DisplayLabel;
                }

                int rowIndex = _grid.Rows.Add(
                    desk.Name,
                    desk.IsActive ? "Aktif" : "Arızalı",
                    studentText);

                DataGridViewRow row = _grid.Rows[rowIndex];
                row.Tag = desk;

                if (!desk.IsActive)
                {
                    row.DefaultCellStyle.BackColor = Color.FromArgb(254, 242, 242);
                    row.DefaultCellStyle.ForeColor = Color.FromArgb(153, 27, 27);
                }
                else
                {
                    row.Cells["ColStatus"].Style.ForeColor = Color.FromArgb(22, 163, 74);
                }
            }

            int total = _data.Desks.Count;
            int active = _data.Desks.Count(d => d.IsActive);
            int disabled = total - active;
            _lblSummary.Text = string.Format("Toplam: {0} masa  |  Aktif: {1}  |  Arızalı: {2}", total, active, disabled);
        }

        private void BtnAddNamed_Click(object sender, EventArgs e)
        {
            string customName = _txtDeskName.Text.Trim();
            int nextNumber = GetNextDeskNumber();

            bool alreadyExists = _data.Desks.Any(d =>
                string.Equals(d.Name, customName, StringComparison.CurrentCultureIgnoreCase));

            string finalName = (string.IsNullOrWhiteSpace(customName) || alreadyExists)
                ? "Masa " + nextNumber
                : customName;

            int nextOrder = _data.Desks.Count == 0 ? 1 : _data.Desks.Max(d => d.Order) + 1;
            _data.Desks.Add(new Desk
            {
                Name = finalName,
                Order = nextOrder,
                IsActive = true
            });

            _txtDeskName.Clear();
            HasChanges = true;
            RefreshGrid();
        }

        private void AddMultipleDesks(int count)
        {
            int nextNum = GetNextDeskNumber();
            int nextOrder = _data.Desks.Count == 0 ? 1 : _data.Desks.Max(d => d.Order) + 1;

            for (int i = 0; i < count; i++)
            {
                _data.Desks.Add(new Desk
                {
                    Name = "Masa " + (nextNum + i),
                    Order = nextOrder + i,
                    IsActive = true
                });
            }

            HasChanges = true;
            RefreshGrid();
        }

        private void BtnRename_Click(object sender, EventArgs e)
        {
            Desk selected = GetSelectedDesk();
            if (selected == null)
            {
                MessageBox.Show("Lütfen adını değiştirmek için bir masa seçin.", "Seçim Yok",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string newName = _txtDeskName.Text.Trim();
            if (string.IsNullOrWhiteSpace(newName))
            {
                MessageBox.Show("Lütfen geçerli bir masa adı girin.", "Eksik Bilgi",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            selected.Name = newName;
            HasChanges = true;
            RefreshGrid();
        }

        private void BtnToggleActive_Click(object sender, EventArgs e)
        {
            Desk selected = GetSelectedDesk();
            if (selected == null)
            {
                MessageBox.Show("Lütfen durumunu değiştirmek için bir masa seçin.", "Seçim Yok",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            selected.IsActive = !selected.IsActive;
            if (!selected.IsActive)
            {
                selected.AssignedStudentId = null;
            }

            HasChanges = true;
            RefreshGrid();
        }

        private void BtnDeleteDesk_Click(object sender, EventArgs e)
        {
            Desk selected = GetSelectedDesk();
            if (selected == null)
            {
                MessageBox.Show("Lütfen silmek için bir masa seçin.", "Seçim Yok",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Student seatedStudent = _data.Students.FirstOrDefault(s =>
                string.Equals(s.Id, selected.AssignedStudentId, StringComparison.Ordinal));

            string message = seatedStudent != null
                ? string.Format("'{0}' üzerinde '{1}' oturuyor.\nMasa silinirse öğrenci açıkta kalanlar listesine düşecektir. Devam etmek istiyor musunuz?",
                    selected.Name, seatedStudent.DisplayLabel)
                : string.Format("'{0}' adlı masayı silmek istediğinize emin misiniz?", selected.Name);

            DialogResult confirm = MessageBox.Show(
                message,
                "Masa Sil",
                MessageBoxButtons.YesNo,
                seatedStudent != null ? MessageBoxIcon.Warning : MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes)
            {
                return;
            }

            _data.Desks.Remove(selected);
            ReorderDesks();
            HasChanges = true;
            RefreshGrid();
        }

        private void BtnReset20_Click(object sender, EventArgs e)
        {
            DialogResult confirm = MessageBox.Show(
                "Mevcut masa listesi ve oturma düzeni temizlenip varsayılan 20 masa (Masa 1 - Masa 20) oluşturulacaktır. Devam etmek istiyor musunuz?",
                "Varsayılan Masalara Sıfırla",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes)
            {
                return;
            }

            _data.Desks = JsonDataService.CreateDefaultDesks(JsonDataService.DefaultDeskCount);
            HasChanges = true;
            RefreshGrid();
        }

        private int GetNextDeskNumber()
        {
            int maxNum = _data.Desks.Count;
            foreach (Desk desk in _data.Desks)
            {
                if (desk.Name != null && desk.Name.StartsWith("Masa ", StringComparison.CurrentCultureIgnoreCase))
                {
                    int num;
                    if (int.TryParse(desk.Name.Substring(5).Trim(), out num) && num > maxNum)
                    {
                        maxNum = num;
                    }
                }
            }

            return maxNum + 1;
        }

        private void ReorderDesks()
        {
            int order = 1;
            foreach (Desk desk in _data.Desks.OrderBy(d => d.Order))
            {
                desk.Order = order++;
            }
        }

        private Desk GetSelectedDesk()
        {
            if (_grid.SelectedRows.Count == 0)
            {
                return null;
            }

            return _grid.SelectedRows[0].Tag as Desk;
        }

        private static Button CreateResponsiveActionButton(string text, Color backColor)
        {
            return new Button
            {
                Text = text,
                Dock = DockStyle.Fill,
                Height = 36,
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 0, 6)
            };
        }
    }
}
