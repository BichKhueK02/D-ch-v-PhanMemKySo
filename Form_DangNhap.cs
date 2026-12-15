using System.ComponentModel;

namespace PhanMemKySo
{
    /// <summary>Màn hình đăng nhập. Mật khẩu chính là mật khẩu mã hóa khóa gốc đóng trong exe.</summary>
    [DesignerCategory("Code")]
    internal sealed class Form_DangNhap : Form
    {
        private const int SO_LAN_SAI_TOI_DA = 3;

        private int _soLanSai;
        private readonly ONhapBoGoc _oMatKhau = new() { Bounds = new Rectangle(40, 156, 320, 48), TabIndex = 0 };
        private readonly Label _thongBao =
            Module_GiaoDien.Nhan("", new Rectangle(40, 210, 320, 26), mau: Module_GiaoDien.Do);

        public Form_DangNhap()
        {
            SuspendLayout();
            Module_GiaoDien.ApDung(this, "Đăng nhập - Ký số", new Size(400, 316));
            StartPosition = FormStartPosition.CenterScreen;

            _oMatKhau.O.UseSystemPasswordChar = true;
            _oMatKhau.O.MaxLength = 64;
            _oMatKhau.O.TextChanged += (_, _) => _thongBao.Text = "";

            var nut = new NutBoGoc("Đăng nhập", KieuNut.Chinh) { Bounds = new Rectangle(40, 244, 154, 48), TabIndex = 1 };
            nut.Click += (_, _) => DangNhap();
            AcceptButton = nut;

            var nutHuongDan = new NutBoGoc("Hướng dẫn", KieuNut.Vien) { Bounds = new Rectangle(206, 244, 154, 48), TabIndex = 2 };
            nutHuongDan.Click += (_, _) => HienHuongDan();

            Controls.AddRange(new Control[]
            {
                new DauTrang("Ký số phần mềm", "PhanMemThiDua2026") { Bounds = new Rectangle(0, 0, 400, 96) },
                Module_GiaoDien.Nhan("Mật khẩu", new Rectangle(40, 122, 320, 26), 10f, true),
                _oMatKhau, _thongBao, nut, nutHuongDan
            });
            ResumeLayout(false);
            PerformLayout();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
            _oMatKhau.O.Focus();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData != Keys.Escape) return base.ProcessCmdKey(ref msg, keyData);
            Close();
            return true;
        }

        private void HienHuongDan()
        {
            using (var huongDan = new Form_HuongDan()) huongDan.ShowDialog(this);
            _oMatKhau.O.Focus();
        }

        private void DangNhap()
        {
            if (_soLanSai >= SO_LAN_SAI_TOI_DA) return;
            string nhap = _oMatKhau.O.Text;
            if (nhap.Length > 0 && Module_ChungThu.MoKhoa(nhap))
            {
                DialogResult = DialogResult.OK;
                return;
            }
            // Ô trống (lỡ bấm Enter) không tính là một lần sai
            if (nhap.Length == 0)
            {
                _thongBao.Text = "Hãy nhập mật khẩu.";
            }
            else if (++_soLanSai >= SO_LAN_SAI_TOI_DA)
            {
                Close(); // Program.cs thấy chưa đăng nhập nên thoát phần mềm
                return;
            }
            else
            {
                _oMatKhau.O.Clear();
                _thongBao.Text = $"Mật khẩu không đúng. Còn {SO_LAN_SAI_TOI_DA - _soLanSai} lần.";
            }
            _oMatKhau.O.Focus();
        }
    }
}
