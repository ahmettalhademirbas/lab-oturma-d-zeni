using System;
using System.Drawing;
using System.Windows.Forms;
using LabOturmaDuzeni.Models;

namespace LabOturmaDuzeni.Controls
{
    public class DeskCardControl : UserControl
    {
        private readonly Label _lblDeskName;
        private readonly Label _lblBadge;
        private readonly Label _lblStudentName;
        private readonly Label _lblSchoolNo;
        private readonly TableLayoutPanel _headerPanel;
        private readonly ContextMenuStrip _contextMenu;
        private readonly ToolStripMenuItem _menuClearDesk;
        private readonly ToolStripMenuItem _menuToggleActive;

        private Color _borderColor = Color.FromArgb(203, 213, 225);
        private int _borderWidth = 1;
        private bool _isSelected;

        public Desk Desk { get; private set; }
        public Student Student { get; private set; }

        public event EventHandler<Desk> CardClicked;
        public event EventHandler<Desk> ClearDeskRequested;
        public event EventHandler<Desk> ToggleActiveRequested;

        public DeskCardControl()
        {
            DoubleBuffered = true;
            MinimumSize = new Size(120, 104);
            Height = 114;
            Margin = new Padding(5);
            Padding = new Padding(2);
            Cursor = Cursors.Hand;
            BackColor = Color.White;

            _headerPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 28,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(6, 0, 6, 0),
                Margin = new Padding(0)
            };
            _headerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F));
            _headerPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
            _headerPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            _lblDeskName = new Label
            {
                Dock = DockStyle.Fill,
                AutoEllipsis = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0)
            };

            _lblBadge = new Label
            {
                Dock = DockStyle.Fill,
                AutoEllipsis = true,
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleRight,
                Margin = new Padding(0)
            };

            _headerPanel.Controls.Add(_lblDeskName, 0, 0);
            _headerPanel.Controls.Add(_lblBadge, 1, 0);

            _lblStudentName = new Label
            {
                Dock = DockStyle.Fill,
                AutoEllipsis = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Padding = new Padding(6, 4, 6, 0)
            };

            _lblSchoolNo = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 22,
                AutoEllipsis = true,
                Font = new Font("Segoe UI", 8.2F, FontStyle.Regular),
                TextAlign = ContentAlignment.TopCenter,
                Padding = new Padding(4, 0, 4, 0)
            };

            Controls.Add(_lblStudentName);
            Controls.Add(_lblSchoolNo);
            Controls.Add(_headerPanel);

            _contextMenu = new ContextMenuStrip();
            _menuClearDesk = new ToolStripMenuItem("Masayı Boşalt");
            _menuClearDesk.Click += (s, e) =>
            {
                if (Desk != null && ClearDeskRequested != null)
                {
                    ClearDeskRequested(this, Desk);
                }
            };

            _menuToggleActive = new ToolStripMenuItem("Arızalı Yap");
            _menuToggleActive.Click += (s, e) =>
            {
                if (Desk != null && ToggleActiveRequested != null)
                {
                    ToggleActiveRequested(this, Desk);
                }
            };

            _contextMenu.Items.Add(_menuClearDesk);
            _contextMenu.Items.Add(_menuToggleActive);
            ContextMenuStrip = _contextMenu;

            AttachClickEvents(this);
        }

        private void AttachClickEvents(Control control)
        {
            control.Click += (s, e) =>
            {
                if (Desk != null && CardClicked != null)
                {
                    CardClicked(this, Desk);
                }
            };

            foreach (Control child in control.Controls)
            {
                AttachClickEvents(child);
            }
        }

        public void Bind(Desk desk, Student student, bool isSelected)
        {
            Desk = desk;
            Student = student;
            _isSelected = isSelected;

            _lblDeskName.Text = desk.Name;

            if (!desk.IsActive)
            {
                BackColor = Color.FromArgb(254, 242, 242);
                _headerPanel.BackColor = Color.FromArgb(254, 226, 226);
                _lblDeskName.ForeColor = Color.FromArgb(153, 27, 27);
                _lblBadge.Text = "ARIZALI";
                _lblBadge.ForeColor = Color.FromArgb(185, 28, 28);
                _lblStudentName.Text = "Devre Dışı";
                _lblStudentName.ForeColor = Color.FromArgb(185, 28, 28);
                _lblSchoolNo.Text = "Dağıtıma dahil değil";
                _lblSchoolNo.ForeColor = Color.FromArgb(185, 28, 28);
                _borderColor = Color.FromArgb(239, 68, 68);
                _borderWidth = 1;
                _menuClearDesk.Enabled = false;
                _menuToggleActive.Text = "Aktif Et";
            }
            else if (student != null)
            {
                BackColor = Color.FromArgb(239, 246, 255);
                _headerPanel.BackColor = Color.FromArgb(219, 234, 254);
                _lblDeskName.ForeColor = Color.FromArgb(30, 58, 138);
                _lblBadge.Text = "DOLU";
                _lblBadge.ForeColor = Color.FromArgb(29, 78, 216);
                _lblStudentName.Text = student.FullName;
                _lblStudentName.ForeColor = Color.FromArgb(15, 23, 42);
                _lblSchoolNo.Text = string.IsNullOrWhiteSpace(student.SchoolNumber)
                    ? string.Empty
                    : "No: " + student.SchoolNumber;
                _lblSchoolNo.ForeColor = Color.FromArgb(71, 85, 105);
                _borderColor = Color.FromArgb(59, 130, 246);
                _borderWidth = 1;
                _menuClearDesk.Enabled = true;
                _menuToggleActive.Text = "Arızalı Yap";
            }
            else
            {
                BackColor = Color.White;
                _headerPanel.BackColor = Color.FromArgb(241, 245, 249);
                _lblDeskName.ForeColor = Color.FromArgb(51, 65, 85);
                _lblBadge.Text = "BOŞ";
                _lblBadge.ForeColor = Color.FromArgb(100, 116, 139);
                _lblStudentName.Text = "Boş Masa";
                _lblStudentName.ForeColor = Color.FromArgb(148, 163, 184);
                _lblSchoolNo.Text = string.Empty;
                _lblSchoolNo.ForeColor = Color.FromArgb(148, 163, 184);
                _borderColor = Color.FromArgb(203, 213, 225);
                _borderWidth = 1;
                _menuClearDesk.Enabled = false;
                _menuToggleActive.Text = "Arızalı Yap";
            }

            if (_isSelected)
            {
                BackColor = Color.FromArgb(254, 243, 199);
                _headerPanel.BackColor = Color.FromArgb(253, 230, 138);
                _borderColor = Color.FromArgb(217, 119, 6);
                _borderWidth = 3;
            }

            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(_borderColor, _borderWidth))
            {
                int offset = _borderWidth / 2;
                e.Graphics.DrawRectangle(
                    pen,
                    offset,
                    offset,
                    Width - _borderWidth,
                    Height - _borderWidth);
            }
        }
    }
}
