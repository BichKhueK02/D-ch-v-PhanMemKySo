using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Reflection;

namespace PhanMemKySo
{
    /// <summary>Bảng màu xanh lá cây và các hàm vẽ dùng chung. Số đo tính theo 96 DPI rồi nhân theo màn hình.</summary>
    internal static class Module_GiaoDien
    {
        public static readonly Color XanhChinh = Color.FromArgb(22, 163, 74);
        public static readonly Color XanhDam = Color.FromArgb(21, 128, 61);
        public static readonly Color XanhSam = Color.FromArgb(20, 83, 45);
        public static readonly Color XanhNhat = Color.FromArgb(220, 252, 231);
        public static readonly Color NenTrang = Color.FromArgb(241, 248, 243);
        public static readonly Color Vien = Color.FromArgb(205, 226, 212);
        public static readonly Color Chu = Color.FromArgb(24, 45, 32);
        public static readonly Color ChuPhu = Color.FromArgb(95, 117, 104);
        public static readonly Color Do = Color.FromArgb(185, 28, 28);
        public static readonly Color Cam = Color.FromArgb(180, 83, 9);

        public static int Px(Control o, float giaTri) => (int)Math.Round(giaTri * o.DeviceDpi / 96f);

        public static GraphicsPath DuongBoGoc(RectangleF vung, float banKinh)
        {
            float d = Math.Max(1f, Math.Min(banKinh * 2, Math.Min(vung.Width, vung.Height)));
            var duong = new GraphicsPath();
            duong.AddArc(vung.X, vung.Y, d, d, 180, 90);
            duong.AddArc(vung.Right - d, vung.Y, d, d, 270, 90);
            duong.AddArc(vung.Right - d, vung.Bottom - d, d, d, 0, 90);
            duong.AddArc(vung.X, vung.Bottom - d, d, d, 90, 90);
            duong.CloseFigure();
            return duong;
        }

        public static void VeKhung(Graphics g, Rectangle vung, float banKinh, Color nen, Color vien,
            float doDay = 1f, bool netDut = false)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var trong = new RectangleF(vung.X + doDay / 2, vung.Y + doDay / 2,
                vung.Width - doDay - 0.5f, vung.Height - doDay - 0.5f);
            using var duong = DuongBoGoc(trong, banKinh);
            using var co = new SolidBrush(nen);
            g.FillPath(co, duong);
            using var but = new Pen(vien, doDay);
            if (netDut) but.DashPattern = new[] { 4f, 3f };
            g.DrawPath(but, duong);
        }

        private static Stream MoBieuTuong() =>
            Assembly.GetExecutingAssembly().GetManifestResourceStream("icon.ico")
            ?? throw new InvalidOperationException("Thiếu icon.ico đóng kèm.");

        public static Icon BieuTuongCuaSo()
        {
            using var nguon = MoBieuTuong();
            return new Icon(nguon);
        }

        public static Bitmap AnhBieuTuong(int kichThuoc)
        {
            using var nguon = MoBieuTuong();
            using var bieuTuong = new Icon(nguon, kichThuoc, kichThuoc);
            return bieuTuong.ToBitmap();
        }

        /// <summary>Thiết lập chung cho mọi cửa sổ.</summary>
        public static void ApDung(Form form, string tieuDe, Size kichThuoc)
        {
            form.AutoScaleDimensions = new SizeF(96F, 96F);
            form.AutoScaleMode = AutoScaleMode.Dpi;
            form.Text = tieuDe;
            form.Icon = BieuTuongCuaSo();
            form.Font = new Font("Segoe UI", 9.75F);
            form.BackColor = NenTrang;
            form.ForeColor = Chu;
            form.FormBorderStyle = FormBorderStyle.FixedSingle;
            form.MaximizeBox = false;
            form.ClientSize = kichThuoc;
        }

        public static Label Nhan(string chu, Rectangle vung, float coChu = 9.75f, bool dam = false,
            Color? mau = null, ContentAlignment canh = ContentAlignment.MiddleLeft) => new()
        {
            Text = chu,
            Bounds = vung,
            Font = new Font(dam ? "Segoe UI Semibold" : "Segoe UI", coChu),
            ForeColor = mau ?? Chu,
            TextAlign = canh,
            UseMnemonic = false,
            AutoEllipsis = true
        };
    }

    internal enum KieuNut { Chinh, Vien, TrenNenXanh }

    /// <summary>Nút bo tròn kiểu web.</summary>
    [DesignerCategory("Code")]
    internal sealed class NutBoGoc : Button
    {
        private readonly KieuNut _kieu;
        private bool _re, _nhan;

        public NutBoGoc(string chu, KieuNut kieu)
        {
            _kieu = kieu;
            Text = chu;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI Semibold", 10F);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnMouseEnter(EventArgs e) { _re = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _re = _nhan = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _nhan = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _nhan = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Module_GiaoDien.NenTrang);
            Color nen, vien, chu;
            if (!Enabled)
            {
                nen = Color.FromArgb(229, 236, 231);
                vien = nen;
                chu = Color.FromArgb(130, 148, 137);
            }
            else if (_kieu == KieuNut.Chinh)
            {
                nen = _nhan ? Module_GiaoDien.XanhSam : _re ? Module_GiaoDien.XanhDam : Module_GiaoDien.XanhChinh;
                vien = nen;
                chu = Color.White;
            }
            else
            {
                nen = _nhan || _re ? Module_GiaoDien.XanhNhat : Color.White;
                vien = _kieu == KieuNut.Vien ? Module_GiaoDien.XanhChinh : nen;
                chu = Module_GiaoDien.XanhDam;
            }
            Module_GiaoDien.VeKhung(g, ClientRectangle, Module_GiaoDien.Px(this, 10), nen, vien, 1.2f);
            if (Focused && ShowFocusCues)
            {
                var trong = Rectangle.Inflate(ClientRectangle, -Module_GiaoDien.Px(this, 4), -Module_GiaoDien.Px(this, 4));
                using var duong = Module_GiaoDien.DuongBoGoc(trong, Module_GiaoDien.Px(this, 7));
                using var but = new Pen(chu) { DashStyle = DashStyle.Dot };
                g.DrawPath(but, duong);
            }
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, chu,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>Ô nhập bo tròn: khung tự vẽ bọc một TextBox không viền.</summary>
    [DesignerCategory("Code")]
    internal sealed class ONhapBoGoc : Panel
    {
        public TextBox O { get; } = new() { BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 13F) };

        public ONhapBoGoc()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
            Cursor = Cursors.IBeam;
            Controls.Add(O);
            O.GotFocus += (_, _) => Invalidate();
            O.LostFocus += (_, _) => Invalidate();
            Click += (_, _) => O.Focus();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int le = Module_GiaoDien.Px(this, 14);
            O.SetBounds(le, (Height - O.Height) / 2, Width - 2 * le, O.Height);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent?.BackColor ?? Module_GiaoDien.NenTrang);
            Module_GiaoDien.VeKhung(e.Graphics, ClientRectangle, Module_GiaoDien.Px(this, 12), Color.White,
                O.Focused ? Module_GiaoDien.XanhChinh : Module_GiaoDien.Vien, O.Focused ? 2f : 1.2f);
        }
    }

    /// <summary>Hộp chọn bo tròn, danh sách thả xuống tự vẽ.</summary>
    [DesignerCategory("Code")]
    internal sealed class ComboBoGoc : Control
    {
        private readonly string[] _cacMuc;
        private int _viTri;
        private bool _re;
        private ToolStripDropDown? _hop;
        private long _lucDong;

        public event EventHandler? ChonThayDoi;

        public ComboBoGoc(string[] cacMuc, int viTri)
        {
            _cacMuc = cacMuc;
            _viTri = viTri;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI Semibold", 11F);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Selectable |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            TabStop = true;
        }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int ViTriChon
        {
            get => _viTri;
            set
            {
                int moi = Math.Clamp(value, 0, _cacMuc.Length - 1);
                if (moi == _viTri) return;
                _viTri = moi;
                Invalidate();
                ChonThayDoi?.Invoke(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseEnter(EventArgs e) { _re = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _re = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();
            // Bấm vào hộp khi danh sách đang mở: Windows đã đóng nó, không mở lại ngay
            if (Environment.TickCount64 - _lucDong > 200) MoDanhSach();
        }

        protected override bool IsInputKey(Keys keyData) =>
            keyData is Keys.Up or Keys.Down or Keys.Enter || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Up) ViTriChon--;
            else if (e.KeyCode == Keys.Down) ViTriChon++;
            else if (e.KeyCode is Keys.Enter or Keys.Space) MoDanhSach();
        }

        private void MoDanhSach()
        {
            var danhSach = new DanhSachChon(_cacMuc, _viTri)
            {
                Font = Font,
                Size = new Size(Width, _cacMuc.Length * Module_GiaoDien.Px(this, 38) + Module_GiaoDien.Px(this, 12))
            };
            var khung = new ToolStripControlHost(danhSach)
            {
                AutoSize = false,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                Size = danhSach.Size
            };
            var hop = new ToolStripDropDown { Padding = Padding.Empty, BackColor = Color.White };
            hop.Items.Add(khung);
            hop.Opened += (_, _) =>
            {
                using var duong = Module_GiaoDien.DuongBoGoc(new RectangleF(0, 0, hop.Width, hop.Height),
                    Module_GiaoDien.Px(this, 12));
                hop.Region = new Region(duong);
                danhSach.Focus();
            };
            hop.Closed += (_, _) =>
            {
                _lucDong = Environment.TickCount64;
                _hop = null;
                if (IsHandleCreated) BeginInvoke(hop.Dispose);
            };
            danhSach.DaChon += i =>
            {
                ViTriChon = i;
                hop.Close();
                Focus();
            };
            danhSach.HuyChon += () => hop.Close();
            _hop = hop;
            hop.Show(this, new Point(0, Height + Module_GiaoDien.Px(this, 4)));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _hop?.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Module_GiaoDien.NenTrang);
            bool noiBat = Enabled && (Focused || _re);
            Module_GiaoDien.VeKhung(g, ClientRectangle, Module_GiaoDien.Px(this, 12),
                Enabled ? Color.White : Module_GiaoDien.NenTrang,
                noiBat ? Module_GiaoDien.XanhChinh : Module_GiaoDien.Vien, Focused ? 2f : 1.2f);
            int le = Module_GiaoDien.Px(this, 14);
            TextRenderer.DrawText(g, _cacMuc[_viTri], Font, new Rectangle(le, 0, Width - 3 * le, Height),
                Enabled ? Module_GiaoDien.Chu : Module_GiaoDien.ChuPhu,
                TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            float x = Width - le - Module_GiaoDien.Px(this, 8), y = Height / 2f, r = Module_GiaoDien.Px(this, 5);
            using var but = new Pen(Module_GiaoDien.XanhDam, Module_GiaoDien.Px(this, 2))
            { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLines(but, new[] { new PointF(x - r, y - r / 2), new PointF(x, y + r / 2), new PointF(x + r, y - r / 2) });
        }

        [DesignerCategory("Code")]
        private sealed class DanhSachChon : Control
        {
            private readonly string[] _cacMuc;
            private int _dangRe;

            public event Action<int>? DaChon;
            public event Action? HuyChon;

            public DanhSachChon(string[] cacMuc, int viTri)
            {
                _cacMuc = cacMuc;
                _dangRe = viTri;
                Cursor = Cursors.Hand;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.Selectable |
                         ControlStyles.OptimizedDoubleBuffer, true);
            }

            private int CaoDong => Module_GiaoDien.Px(this, 38);
            private int LeTren => Module_GiaoDien.Px(this, 6);
            private int DongTai(int y) => Math.Clamp((y - LeTren) / Math.Max(1, CaoDong), 0, _cacMuc.Length - 1);

            protected override void OnMouseMove(MouseEventArgs e)
            {
                int dong = DongTai(e.Y);
                if (dong != _dangRe) { _dangRe = dong; Invalidate(); }
            }

            protected override void OnMouseUp(MouseEventArgs e) => DaChon?.Invoke(DongTai(e.Y));

            protected override bool IsInputKey(Keys keyData) =>
                keyData is Keys.Up or Keys.Down or Keys.Enter or Keys.Escape || base.IsInputKey(keyData);

            protected override void OnKeyDown(KeyEventArgs e)
            {
                if (e.KeyCode is Keys.Up or Keys.Down)
                {
                    _dangRe = Math.Clamp(_dangRe + (e.KeyCode == Keys.Up ? -1 : 1), 0, _cacMuc.Length - 1);
                    Invalidate();
                }
                else if (e.KeyCode is Keys.Enter or Keys.Space) DaChon?.Invoke(_dangRe);
                else if (e.KeyCode == Keys.Escape) HuyChon?.Invoke();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(Color.White);
                Module_GiaoDien.VeKhung(g, ClientRectangle, Module_GiaoDien.Px(this, 12), Color.White,
                    Module_GiaoDien.XanhChinh, 1.2f);
                int le = Module_GiaoDien.Px(this, 6);
                for (int i = 0; i < _cacMuc.Length; i++)
                {
                    var dong = new Rectangle(le, LeTren + i * CaoDong, Width - 2 * le, CaoDong);
                    if (i == _dangRe)
                        Module_GiaoDien.VeKhung(g, dong, Module_GiaoDien.Px(this, 8),
                            Module_GiaoDien.XanhNhat, Module_GiaoDien.XanhNhat);
                    TextRenderer.DrawText(g, _cacMuc[i], Font,
                        new Rectangle(dong.X + le, dong.Y, dong.Width - le, dong.Height), Module_GiaoDien.Chu,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
            }
        }
    }

    /// <summary>Thẻ trắng bo tròn chứa một bước thao tác.</summary>
    [DesignerCategory("Code")]
    internal sealed class TheTrang : Panel
    {
        public TheTrang()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.White;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent?.BackColor ?? Module_GiaoDien.NenTrang);
            Module_GiaoDien.VeKhung(e.Graphics, ClientRectangle, Module_GiaoDien.Px(this, 16),
                Color.White, Module_GiaoDien.Vien);
        }
    }

    /// <summary>Dải tiêu đề màu xanh: biểu tượng, tên và dòng phụ.</summary>
    [DesignerCategory("Code")]
    internal sealed class DauTrang : Panel
    {
        private readonly string _tieuDe, _dongPhu;
        private readonly Bitmap _anh = Module_GiaoDien.AnhBieuTuong(128);
        private readonly Font _chuLon = new("Segoe UI Semibold", 15F);
        private readonly Font _chuNho = new("Segoe UI", 9.25F);

        public DauTrang(string tieuDe, string dongPhu)
        {
            _tieuDe = tieuDe;
            _dongPhu = dongPhu;
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Module_GiaoDien.XanhDam;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            int P(float v) => Module_GiaoDien.Px(this, v);
            var nenAnh = new Rectangle(P(22), (Height - P(52)) / 2, P(52), P(52));
            Module_GiaoDien.VeKhung(g, nenAnh, P(14), Color.White, Color.White);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(_anh, Rectangle.Inflate(nenAnh, -P(7), -P(7)));
            TextRenderer.DrawText(g, _tieuDe, _chuLon, new Point(P(86), Height / 2 - P(28)), Color.White,
                TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, _dongPhu, _chuNho, new Point(P(88), Height / 2 + P(4)),
                Module_GiaoDien.XanhNhat, TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _anh.Dispose();
                _chuLon.Dispose();
                _chuNho.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
