using System.ComponentModel;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace PhanMemKySo
{
    /// <summary>Cửa sổ chính: chọn thời gian ký, chọn tệp, ký số; cài chứng thư vào máy.</summary>
    [DesignerCategory("Code")]
    internal sealed class Form_KySo : Form
    {
        private const int SO_THANG_MAC_DINH = 12;

        private readonly ComboBoGoc _comboThoiHan;
        private readonly Label _nhanHanDen;
        private readonly CheckBox _chonDauThoiGian = new()
        {
            Text = "Đóng dấu thời gian (cần Internet)",
            Checked = true,
            AutoSize = false,
            BackColor = Color.White,
            Cursor = Cursors.Hand,
            Bounds = new Rectangle(380, 12, 264, 26)
        };
        private readonly DanhSachTep _danhSach = new() { Dock = DockStyle.Fill };
        private readonly Label _nhanTrong;
        private readonly NutBoGoc _nutChon = new("＋ Chọn tệp", KieuNut.Chinh) { Bounds = new Rectangle(382, 12, 132, 36) };
        private readonly NutBoGoc _nutXoa = new("Xóa danh sách", KieuNut.Vien) { Bounds = new Rectangle(522, 12, 122, 36) };
        private readonly NutBoGoc _nutKy = new("KÝ SỐ", KieuNut.Chinh) { Bounds = new Rectangle(20, 522, 300, 54) };
        private readonly NutBoGoc _nutXuat = new("Xuất bộ cài đặt", KieuNut.Vien) { Bounds = new Rectangle(332, 522, 150, 54) };
        private readonly NutBoGoc _nutCai = new("Cài chứng thư vào máy", KieuNut.Vien) { Bounds = new Rectangle(494, 522, 186, 54) };
        private readonly Label _trangThai;
        private bool _dangKy;
        private bool _yeuCauDung;

        public Form_KySo()
        {
            SuspendLayout();
            Module_GiaoDien.ApDung(this, "Ký số - PhanMemThiDua2026", new Size(700, 648));
            StartPosition = FormStartPosition.CenterScreen;

            // Tiêu đề
            var dauTrang = new DauTrang("Ký số phần mềm", "PhanMemThiDua2026") { Bounds = new Rectangle(0, 0, 700, 96) };
            var nutHuongDan = new NutBoGoc("Hướng dẫn sử dụng", KieuNut.TrenNenXanh) { Bounds = new Rectangle(504, 28, 176, 40) };
            nutHuongDan.Click += (_, _) => HienHuongDan();
            dauTrang.Controls.Add(nutHuongDan);

            // Bước 1
            int viTri = Math.Max(0, Array.IndexOf(Module_ChungThu.CAC_THOI_HAN_THANG, SO_THANG_MAC_DINH));
            _comboThoiHan = new ComboBoGoc(
                Module_ChungThu.CAC_THOI_HAN_THANG.Select(t => $"{t} tháng").ToArray(), viTri)
            { Bounds = new Rectangle(20, 44, 240, 42) };
            _nhanHanDen = Module_GiaoDien.Nhan("", new Rectangle(276, 44, 368, 42), 10f, false, Module_GiaoDien.ChuPhu);
            _comboThoiHan.ChonThayDoi += (_, _) => CapNhatHanDen();
            _chonDauThoiGian.CheckedChanged += (_, _) => CapNhatHanDen();
            var the1 = new TheTrang { Bounds = new Rectangle(20, 110, 660, 102) };
            the1.Controls.AddRange(new Control[]
            {
                Module_GiaoDien.Nhan("1. Chọn thời gian ký", new Rectangle(20, 12, 300, 26), 11f, true),
                _comboThoiHan, _nhanHanDen, _chonDauThoiGian
            });

            // Bước 2
            _nhanTrong = Module_GiaoDien.Nhan("Kéo thả tệp vào đây\nhoặc bấm \"Chọn tệp\"",
                Rectangle.Empty, 10.5f, false, Module_GiaoDien.ChuPhu, ContentAlignment.MiddleCenter);
            _nhanTrong.Dock = DockStyle.Fill;
            var vungTep = new Panel { Bounds = new Rectangle(20, 58, 624, 222), BackColor = Color.White };
            vungTep.Controls.Add(_danhSach);
            vungTep.Controls.Add(_nhanTrong);
            var the2 = new TheTrang { Bounds = new Rectangle(20, 224, 660, 286) };
            the2.Controls.AddRange(new Control[]
            {
                Module_GiaoDien.Nhan("2. Chọn tệp ký", new Rectangle(20, 17, 300, 26), 11f, true),
                _nutChon, _nutXoa, vungTep
            });
            foreach (Control o in new Control[] { _danhSach, _nhanTrong })
            {
                o.AllowDrop = true;
                o.DragEnter += (_, e) => e.Effect = !_dangKy && e.Data?.GetDataPresent(DataFormats.FileDrop) == true
                    ? DragDropEffects.Copy : DragDropEffects.None;
                o.DragDrop += (_, e) =>
                {
                    if (!_dangKy && e.Data?.GetData(DataFormats.FileDrop) is string[] duongDan) ThemDuongDan(duongDan);
                };
            }
            _danhSach.DanhSachThayDoi += (_, _) => CapNhatDanhSach();
            _nutChon.Click += (_, _) => ChonTep();
            _nutXoa.Click += (_, _) => _danhSach.XoaHet();

            // Bước 3
            _nutKy.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            _nutKy.Click += async (_, _) => await KyTatCa();
            _nutCai.Click += (_, _) => CaiChungThu();
            _nutXuat.Click += (_, _) => XuatChungThu();
            _trangThai = Module_GiaoDien.Nhan("", new Rectangle(20, 582, 660, 30), 9.75f, true,
                canh: ContentAlignment.MiddleCenter);
            var chanTrang = Module_GiaoDien.Nhan(ThongTinChanTrang(), new Rectangle(0, 616, 700, 24), 8.5f, false,
                Module_GiaoDien.ChuPhu, ContentAlignment.MiddleCenter);

            Controls.AddRange(new Control[] { dauTrang, the1, the2, _nutKy, _nutXuat, _nutCai, _trangThai, chanTrang });
            ResumeLayout(false);
            PerformLayout();

            CapNhatHanDen();
            CapNhatDanhSach();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            CapNhatNutCai();
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            if (!_dangKy) CapNhatNutCai(); // chứng thư có thể bị gỡ/cài ngoài phần mềm
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_dangKy)
            {
                // Không ngắt giữa chừng để tránh hỏng tệp đang ký
                e.Cancel = true;
                _yeuCauDung = true;
                BaoTrangThai("Đang ký, sẽ dừng sau tệp hiện tại rồi bạn đóng lại.", Module_GiaoDien.Cam);
                return;
            }
            base.OnFormClosing(e);
        }

        private int SoThang => Module_ChungThu.CAC_THOI_HAN_THANG[_comboThoiHan.ViTriChon];

        private static string ThongTinChanTrang()
        {
            var asm = typeof(Form_KySo).Assembly;
            string congTy = asm.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? "TrungKien";
            string phienBan = asm.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
            return $"{congTy}  •  {Module_ChungThu.DIEN_THOAI}  •  {Module_ChungThu.EMAIL}  •  Phiên bản {phienBan}";
        }

        private void CapNhatHanDen() =>
            _nhanHanDen.Text = _chonDauThoiGian.Checked
                ? $"Chứng thư ký đến {DateTime.Now.AddMonths(SoThang):dd/MM/yyyy}; có dấu thời gian thì vẫn hợp lệ sau đó"
                : $"Chữ ký có hiệu lực đến ngày {DateTime.Now.AddMonths(SoThang):dd/MM/yyyy}";

        private void CapNhatDanhSach()
        {
            bool coTep = _danhSach.Items.Count > 0;
            _danhSach.Visible = coTep;
            _nhanTrong.Visible = !coTep;
            _nutKy.Enabled = coTep && !_dangKy;
            _nutKy.Text = coTep ? $"KÝ SỐ ({_danhSach.Items.Count} tệp)" : "KÝ SỐ";
            _nutXoa.Enabled = coTep && !_dangKy;
            if (!_dangKy) BaoTrangThai("", Module_GiaoDien.Chu);
        }

        private void BaoTrangThai(string noiDung, Color mau)
        {
            _trangThai.ForeColor = mau;
            _trangThai.Text = noiDung;
        }

        private void HienHuongDan()
        {
            using var huongDan = new Form_HuongDan();
            huongDan.ShowDialog(this);
        }

        private void ChonTep()
        {
            using var hopChon = new OpenFileDialog
            {
                Title = "Chọn tệp cần ký",
                Multiselect = true,
                Filter = "Tệp chương trình|*.exe;*.dll;*.msi;*.cab;*.ocx;*.sys|Tất cả tệp|*.*"
            };
            if (hopChon.ShowDialog(this) == DialogResult.OK) ThemDuongDan(hopChon.FileNames);
        }

        /// <summary>Thả cả thư mục: chỉ lấy .exe/.msi ở cấp đầu (không tự ký lại .dll của thư viện bên thứ ba).</summary>
        private void ThemDuongDan(IEnumerable<string> cacDuongDan)
        {
            var cacTep = new List<string>();
            string? loi = null;
            foreach (string duongDan in cacDuongDan)
            {
                if (!Directory.Exists(duongDan)) { cacTep.Add(duongDan); continue; }
                try
                {
                    cacTep.AddRange(Directory.GetFiles(duongDan)
                        .Where(t => Path.GetExtension(t).ToLowerInvariant() is ".exe" or ".msi"));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { loi = ex.Message; }
            }
            _danhSach.Them(cacTep);
            if (loi != null) BaoTrangThai("Không đọc được thư mục: " + loi, Module_GiaoDien.Do);
        }

        private async Task KyTatCa()
        {
            if (_dangKy || _danhSach.Items.Count == 0) return;
            MucTep[] cacMuc = _danhSach.CacMuc.ToArray();
            int soThang = SoThang, thanhCong = 0, thieuDau = 0;
            bool canDau = _chonDauThoiGian.Checked, thuDongDau = canDau;
            foreach (var muc in cacMuc) (muc.TrangThai, muc.Mau) = ("Chờ ký", Module_GiaoDien.ChuPhu);
            DatTrangThaiKy(true);
            try
            {
                BaoTrangThai("Đang tạo chứng thư ký…", Module_GiaoDien.Chu);
                using X509Certificate2 chungThuKy = await Task.Run(() => Module_ChungThu.TaoChungThuKy(soThang));
                using X509Certificate2 chungThuGoc = Module_ChungThu.NapGocCongKhai();
                using X509Certificate2 chungThuCapPhat = Module_ChungThu.NapCapPhatCongKhai();
                var dinhKem = new[] { chungThuCapPhat, chungThuGoc };
                for (int i = 0; i < cacMuc.Length && !_yeuCauDung; i++)
                {
                    MucTep muc = cacMuc[i];
                    BaoTrangThai($"Đang ký {i + 1}/{cacMuc.Length}: {Path.GetFileName(muc.DuongDan)}", Module_GiaoDien.Chu);
                    (muc.TrangThai, muc.Mau) = ("Đang ký…", Module_GiaoDien.Chu);
                    _danhSach.TopIndex = Math.Max(0, i - 2);
                    _danhSach.Invalidate();
                    try
                    {
                        bool dongDau = thuDongDau;
                        bool coDau = await Task.Run(
                            () => Module_KySo.Ky(muc.DuongDan, chungThuKy, dinhKem, dongDau));
                        // Không lấy được dấu (thường do mất mạng): các tệp sau không chờ máy chủ nữa
                        if (dongDau && !coDau) thuDongDau = false;
                        if (canDau && !coDau) thieuDau++;
                        (muc.TrangThai, muc.Mau) = !canDau ? ("✔ Đã ký", Module_GiaoDien.XanhDam)
                            : coDau ? ("✔ Đã ký, có dấu giờ", Module_GiaoDien.XanhDam)
                            : ("✔ Đã ký, thiếu dấu giờ", Module_GiaoDien.Cam);
                        thanhCong++;
                    }
                    catch (Exception ex) when (ex is InvalidOperationException or IOException
                        or UnauthorizedAccessException or Win32Exception)
                    {
                        (muc.TrangThai, muc.Mau) = (ex.Message, Module_GiaoDien.Do);
                    }
                    _danhSach.Invalidate();
                }
                string ketQua = $"Đã ký {thanhCong}/{cacMuc.Length} tệp";
                if (thanhCong > 0 && (!canDau || thieuDau > 0))
                    ketQua += $", hiệu lực đến {chungThuKy.NotAfter:dd/MM/yyyy}";
                if (thieuDau > 0) ketQua += $" ({thieuDau} tệp không lấy được dấu thời gian)";
                BaoTrangThai(ketQua + ".", thanhCong != cacMuc.Length ? Module_GiaoDien.Do
                    : thieuDau > 0 ? Module_GiaoDien.Cam : Module_GiaoDien.XanhDam);
            }
            catch (Exception ex) when (ex is CryptographicException or InvalidOperationException)
            {
                BaoTrangThai("Không tạo được chứng thư ký: " + ex.Message, Module_GiaoDien.Do);
            }
            finally { DatTrangThaiKy(false); }
        }

        private void DatTrangThaiKy(bool dangKy)
        {
            _dangKy = dangKy;
            _yeuCauDung = false;
            _comboThoiHan.Enabled = _nutChon.Enabled = _chonDauThoiGian.Enabled = !dangKy;
            _danhSach.ChoPhepBo = !dangKy;
            _nutXoa.Enabled = _nutKy.Enabled = !dangKy && _danhSach.Items.Count > 0;
            if (dangKy) _nutCai.Enabled = false;
            else CapNhatNutCai();
        }

        /// <summary>Chỉ ghi phần công khai (chứng thư, danh sách thu hồi, lời hướng dẫn): đưa thư mục này cho máy khác hoặc cho quản trị mạng.</summary>
        private void XuatChungThu()
        {
            using var hopChon = new FolderBrowserDialog
            {
                Description = "Chọn thư mục để ghi bộ cài đặt chứng thư (không chứa khóa ký)",
                UseDescriptionForTitle = true
            };
            if (hopChon.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                string thuMuc = Path.Combine(hopChon.SelectedPath, "ChungThu_PhanMemThiDua2026");
                Directory.CreateDirectory(thuMuc);
                Module_ChungThu.XuatBoCaiDat(thuMuc);
                BaoTrangThai("Đã xuất bộ cài đặt (không chứa khóa ký): " + thuMuc, Module_GiaoDien.XanhDam);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException
                or InvalidOperationException)
            {
                BaoTrangThai("Không xuất được: " + ex.Message, Module_GiaoDien.Do);
            }
        }

        private void CapNhatNutCai()
        {
            try
            {
                TrangThaiCai trangThai = Module_ChungThu.DocTrangThaiCai();
                bool quanTri = Module_ChungThu.LaQuanTri();
                (_nutCai.Text, _nutCai.Enabled) = trangThai switch
                {
                    TrangThaiCai.ToanMay => ("✔ Đã cài chứng thư", false),
                    TrangThaiCai.TaiKhoan when !quanTri => ("✔ Đã cài chứng thư", false),
                    TrangThaiCai.TaiKhoan => ("Cài cho toàn máy", true),
                    _ => ("Cài chứng thư vào máy", true)
                };
            }
            catch (Exception ex) when (ex is CryptographicException or InvalidOperationException)
            {
                _nutCai.Enabled = false;
                BaoTrangThai("Không đọc được chứng thư: " + ex.Message, Module_GiaoDien.Do);
            }
        }

        private void CaiChungThu()
        {
            bool quanTri = Module_ChungThu.LaQuanTri();
            // Cài cho tài khoản thì Windows tự hỏi lại; cài toàn máy Windows không hỏi nên phần mềm hỏi
            if (quanTri && MessageBox.Show(this,
                    "Cài chứng thư số cho toàn bộ máy?\n\nSau khi cài, máy sẽ tin cậy các tệp ký bằng chứng thư do phần mềm này cấp (chỉ ký mã, chỉ qua chứng thư cấp phát).",
                    Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                Module_ChungThu.Cai();
                CapNhatNutCai();
                BaoTrangThai(quanTri
                    ? "Đã cài chứng thư cho toàn bộ máy."
                    : "Đã cài chứng thư cho tài khoản này (muốn cài toàn máy: xem Hướng dẫn).", Module_GiaoDien.XanhDam);
            }
            catch (Exception ex) when (ex is CryptographicException or Win32Exception or UnauthorizedAccessException)
            {
                CapNhatNutCai();
                BaoTrangThai("Chưa cài chứng thư: " + ex.Message, Module_GiaoDien.Do);
            }
        }
    }
}
