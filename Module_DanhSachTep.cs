using System.ComponentModel;

namespace PhanMemKySo
{
    internal sealed class MucTep
    {
        public MucTep(string duongDan) => DuongDan = duongDan;
        public string DuongDan { get; }
        public string TrangThai { get; set; } = "";
        public Color Mau { get; set; } = Module_GiaoDien.ChuPhu;
        public override string ToString() => DuongDan;
    }

    /// <summary>Danh sách tệp cần ký, mỗi dòng có tên, thư mục, trạng thái và nút ✕ để bỏ.</summary>
    [DesignerCategory("Code")]
    internal sealed class DanhSachTep : ListBox
    {
        private readonly Font _chuTen = new("Segoe UI Semibold", 10F);
        private readonly Font _chuPhu = new("Segoe UI", 8.5F);

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ChoPhepBo { get; set; } = true;

        public event EventHandler? DanhSachThayDoi;

        public DanhSachTep()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            BorderStyle = BorderStyle.None;
            IntegralHeight = false;
            SelectionMode = SelectionMode.MultiExtended;
            BackColor = Color.White;
        }

        public IEnumerable<MucTep> CacMuc => Items.Cast<MucTep>();

        public void Them(IEnumerable<string> cacTep)
        {
            var daCo = new HashSet<string>(CacMuc.Select(m => m.DuongDan), StringComparer.OrdinalIgnoreCase);
            foreach (string tep in cacTep)
                if (daCo.Add(tep))
                {
                    var muc = new MucTep(tep);
                    if (!File.Exists(tep)) (muc.TrangThai, muc.Mau) = ("Không tìm thấy", Module_GiaoDien.Cam);
                    Items.Add(muc);
                }
            DanhSachThayDoi?.Invoke(this, EventArgs.Empty);
        }

        public void XoaHet()
        {
            Items.Clear();
            DanhSachThayDoi?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ItemHeight = Module_GiaoDien.Px(this, 50);
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            ItemHeight = Module_GiaoDien.Px(this, 50);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Invalidate();
        }

        private Rectangle VungNutBo(Rectangle dong) =>
            new(dong.Right - Module_GiaoDien.Px(this, 36), dong.Y, Module_GiaoDien.Px(this, 36), dong.Height);

        private int DongTrenNutBo(Point diem)
        {
            int i = IndexFromPoint(diem);
            if (i < 0 || i >= Items.Count) return -1;
            return VungNutBo(GetItemRectangle(i)).Contains(diem) ? i : -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Cursor = ChoPhepBo && DongTrenNutBo(e.Location) >= 0 ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int i = DongTrenNutBo(e.Location);
            if (!ChoPhepBo || e.Button != MouseButtons.Left || i < 0) return;
            Items.RemoveAt(i);
            DanhSachThayDoi?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!ChoPhepBo || e.KeyCode != Keys.Delete) return;
            foreach (MucTep muc in SelectedItems.Cast<MucTep>().ToArray()) Items.Remove(muc);
            DanhSachThayDoi?.Invoke(this, EventArgs.Empty);
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count) return;
            var muc = (MucTep)Items[e.Index];
            var g = e.Graphics;
            int P(float v) => Module_GiaoDien.Px(this, v);
            using (var co = new SolidBrush(Color.White)) g.FillRectangle(co, e.Bounds);
            var dong = Rectangle.Inflate(e.Bounds, -P(1), -P(3));
            bool chon = (e.State & DrawItemState.Selected) != 0;
            Module_GiaoDien.VeKhung(g, dong, P(10),
                chon ? Module_GiaoDien.XanhNhat : Module_GiaoDien.NenTrang,
                chon ? Module_GiaoDien.XanhChinh : Module_GiaoDien.NenTrang);

            string duoi = Path.GetExtension(muc.DuongDan).TrimStart('.').ToUpperInvariant();
            var the = new Rectangle(dong.X + P(8), dong.Y + (dong.Height - P(28)) / 2, P(40), P(28));
            Module_GiaoDien.VeKhung(g, the, P(7), Module_GiaoDien.XanhChinh, Module_GiaoDien.XanhChinh);
            TextRenderer.DrawText(g, duoi.Length > 3 ? duoi[..3] : duoi, _chuPhu, the, Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            int trai = the.Right + P(10), rongTrangThai = P(190);
            int rong = dong.Right - trai - rongTrangThai - P(40);
            TextRenderer.DrawText(g, Path.GetFileName(muc.DuongDan), _chuTen,
                new Rectangle(trai, dong.Y + P(2), rong, dong.Height / 2), Module_GiaoDien.Chu,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, Path.GetDirectoryName(muc.DuongDan), _chuPhu,
                new Rectangle(trai, dong.Y + dong.Height / 2, rong, dong.Height / 2 - P(2)), Module_GiaoDien.ChuPhu,
                TextFormatFlags.PathEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, muc.TrangThai, _chuPhu,
                new Rectangle(dong.Right - rongTrangThai - P(36), dong.Y, rongTrangThai, dong.Height), muc.Mau,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak |
                TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "✕", _chuTen, VungNutBo(dong), Module_GiaoDien.ChuPhu,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _chuTen.Dispose();
                _chuPhu.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
