using System.ComponentModel;

namespace PhanMemKySo
{
    /// <summary>
    /// Tạo hệ thống chứng thư mới (một lần, trên máy phát triển): đặt mật khẩu khóa cấp phát (đóng trong exe),
    /// mật khẩu khóa gốc và nơi cất khóa gốc ngoại tuyến (USB).
    /// </summary>
    [DesignerCategory("Code")]
    internal sealed class Form_TaoHeThong : Form
    {
        private readonly string _thuMucKhoa;
        private readonly ONhapBoGoc _oCapPhat = new() { Bounds = new Rectangle(40, 166, 380, 48), TabIndex = 0 };
        private readonly ONhapBoGoc _oCapPhat2 = new() { Bounds = new Rectangle(40, 252, 380, 48), TabIndex = 1 };
        private readonly ONhapBoGoc _oGoc = new() { Bounds = new Rectangle(40, 360, 380, 48), TabIndex = 2 };
        private readonly ONhapBoGoc _oGoc2 = new() { Bounds = new Rectangle(40, 446, 380, 48), TabIndex = 3 };
        private readonly Label _noiLuu = Module_GiaoDien.Nhan("Chưa chọn nơi cất khóa gốc", new Rectangle(40, 538, 380, 44), 9f, false, Module_GiaoDien.ChuPhu);
        private readonly Label _thongBao = Module_GiaoDien.Nhan("", new Rectangle(40, 586, 380, 44), mau: Module_GiaoDien.Do);
        private string? _tepKhoaGoc;

        public Form_TaoHeThong(string thuMucKhoa)
        {
            _thuMucKhoa = thuMucKhoa;
            SuspendLayout();
            Module_GiaoDien.ApDung(this, "Tạo hệ thống chứng thư", new Size(460, 724));
            StartPosition = FormStartPosition.CenterScreen;
            foreach (var o in new[] { _oCapPhat, _oCapPhat2, _oGoc, _oGoc2 })
            {
                o.O.UseSystemPasswordChar = true;
                o.O.MaxLength = 64;
            }
            var nutChon = new NutBoGoc("Chọn nơi cất khóa gốc (USB)…", KieuNut.Vien) { Bounds = new Rectangle(40, 500, 380, 36), TabIndex = 4 };
            nutChon.Click += (_, _) => ChonNoiLuu();
            var nut = new NutBoGoc("Tạo hệ thống chứng thư", KieuNut.Chinh) { Bounds = new Rectangle(90, 636, 280, 48), TabIndex = 5 };
            nut.Click += (_, _) => Tao();
            Controls.AddRange(new Control[]
            {
                new DauTrang("Tạo hệ thống chứng thư", "Làm một lần trên máy phát triển") { Bounds = new Rectangle(0, 0, 460, 96) },
                Module_GiaoDien.Nhan($"Mỗi mật khẩu ít nhất {Module_ChungThu.DO_DAI_MAT_KHAU} ký tự, nên là câu dài; hai mật khẩu phải khác nhau. " +
                    "Quên thì không lấy lại được.", new Rectangle(40, 100, 380, 44), 9f),
                Module_GiaoDien.Nhan("Mật khẩu ký (dùng hằng ngày, đóng trong exe)", new Rectangle(40, 142, 380, 24), 9.5f, true),
                _oCapPhat,
                Module_GiaoDien.Nhan("Nhập lại", new Rectangle(40, 228, 380, 24), 9.5f, true),
                _oCapPhat2,
                Module_GiaoDien.Nhan("Mật khẩu khóa gốc (cất ngoại tuyến)", new Rectangle(40, 336, 380, 24), 9.5f, true),
                _oGoc,
                Module_GiaoDien.Nhan("Nhập lại", new Rectangle(40, 422, 380, 24), 9.5f, true),
                _oGoc2, nutChon, _noiLuu, _thongBao, nut
            });
            AcceptButton = nut;
            ResumeLayout(false);
            PerformLayout();
        }

        private void ChonNoiLuu()
        {
            using var hop = new SaveFileDialog
            {
                Title = "Nơi cất khóa gốc (nên là USB, không để trong thư mục dự án)",
                Filter = "Khóa gốc (*.pfx)|*.pfx",
                FileName = "KhoaGoc_PhanMemThiDua2026.pfx",
                OverwritePrompt = true
            };
            if (hop.ShowDialog(this) != DialogResult.OK) return;
            _tepKhoaGoc = hop.FileName;
            _noiLuu.Text = _tepKhoaGoc;
        }

        private void Tao()
        {
            string capPhat = _oCapPhat.O.Text, goc = _oGoc.O.Text;
            int dai = Module_ChungThu.DO_DAI_MAT_KHAU;
            if (capPhat.Length < dai || goc.Length < dai) { _thongBao.Text = $"Mỗi mật khẩu phải có ít nhất {dai} ký tự."; return; }
            if (capPhat != _oCapPhat2.O.Text || goc != _oGoc2.O.Text) { _thongBao.Text = "Có ô nhập lại chưa giống."; return; }
            if (capPhat == goc) { _thongBao.Text = "Hai mật khẩu phải khác nhau."; return; }
            if (_tepKhoaGoc == null) { _thongBao.Text = "Hãy chọn nơi cất khóa gốc."; return; }
            string? duAn = Path.GetDirectoryName(_thuMucKhoa);
            if (duAn != null && Path.GetFullPath(_tepKhoaGoc).StartsWith(duAn, StringComparison.OrdinalIgnoreCase))
            {
                _thongBao.Text = "Không cất khóa gốc trong thư mục dự án. Hãy chọn USB hoặc thư mục khác.";
                return;
            }
            try
            {
                Cursor = Cursors.WaitCursor;
                Module_ChungThu.TaoHeThong(_thuMucKhoa, capPhat, goc, _tepKhoaGoc);
                Cursor = Cursors.Default;
                MessageBox.Show(this,
                    "Đã tạo hệ thống chứng thư.\n\n" +
                    "1. Khóa gốc đã ghi ra: " + _tepKhoaGoc + "\n   Chép ra USB cất riêng, nhớ mật khẩu gốc, rồi xóa khỏi máy này.\n" +
                    "2. Giá trị ghim cho phần mềm thi đua nằm ở KhoaKy\\" + Module_ChungThu.TEP_GHIM + "\n" +
                    "3. Hãy Publish lại phần mềm ký số để dùng khóa mới.", Text);
                Close();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException
                or System.Security.Cryptography.CryptographicException)
            {
                Cursor = Cursors.Default;
                _thongBao.Text = "Không tạo được: " + ex.Message;
            }
        }
    }
}
