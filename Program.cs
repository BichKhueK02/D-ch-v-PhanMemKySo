using System.Security.Cryptography;

// DllImport tới DLL không phải KnownDLL (uxtheme, dwmapi, rstrtmgr, mssign32...) chỉ tìm trong System32, không tìm cạnh exe
// (chống đặt DLL giả cạnh exe / trong thư mục tạm). Giống phần mềm thi đua.
[assembly: System.Runtime.InteropServices.DefaultDllImportSearchPaths(System.Runtime.InteropServices.DllImportSearchPath.System32)]
namespace PhanMemKySo
{
    internal static class Program
    {
        /// <summary>Tham số MSBuild dùng để ký tệp exe vừa đóng gói (xem PhanMemKySo.csproj).</summary>
        private const string THAM_SO_KY_BAN_PHAT_HANH = "--ky-ban-phat-hanh";
        /// <summary>Máy phát triển: thu hồi chứng thư ký theo số seri (xem KhoaKy\NhatKyCapChungThu.csv), rồi Publish lại.</summary>
        private const string THAM_SO_THU_HOI = "--thu-hoi";

        [STAThread]
        private static int Main(string[] thamSo)
        {
            ApplicationConfiguration.Initialize();

            if (!Module_ChungThu.CoHeThong())
            {
                // Chỉ máy phát triển (bản trong bin) tạo được hệ thống chứng thư; bản phát hành thiếu dữ liệu là bản hỏng
                if (LaBanBienDich() && Module_ChungThu.TimThuMucKhoa() is string thuMucKhoa)
                {
                    using var taoHeThong = new Form_TaoHeThong(thuMucKhoa);
                    Application.Run(taoHeThong);
                    return thamSo.Length == 0 ? 0 : 1;
                }
                MessageBox.Show("Phần mềm thiếu dữ liệu chứng thư đóng kèm, hãy dùng bản phát hành gốc.", "Ký số");
                return 1;
            }

            if (thamSo.Length == 2 && thamSo[0] == THAM_SO_THU_HOI && LaBanBienDich())
                return ThuHoi(thamSo[1]);
            if (thamSo.Length == 2 && thamSo[0] == THAM_SO_KY_BAN_PHAT_HANH && LaBanBienDich())
                return KyBanPhatHanh(thamSo[1]);

            using (var dangNhap = new Form_DangNhap())
                if (dangNhap.ShowDialog() != DialogResult.OK) return 0;
            Application.Run(new Form_KySo());
            return 0;
        }

        /// <summary>
        /// Chỉ bản biên dịch trong thư mục bin (chưa gói một tệp) mới nhận tham số dòng lệnh. Bản phát hành
        /// không nhận, để không ai dùng nó ký tệp mà bỏ qua đăng nhập.
        /// </summary>
        private static bool LaBanBienDich()
        {
#pragma warning disable IL3000 // Location rỗng khi đóng gói một tệp: chính là dấu hiệu cần kiểm tra
            return typeof(Program).Assembly.Location.Length > 0;
#pragma warning restore IL3000
        }

        private static int ThuHoi(string soSeri)
        {
            try
            {
                Module_ChungThu.ThuHoiChungThuKy(Module_ChungThu.TimThuMucKhoa() ?? throw new InvalidOperationException("Không thấy thư mục KhoaKy"), soSeri);
                Console.WriteLine($"Da them {soSeri} vao danh sach thu hoi. Hay Publish lai va cai lai chung thu tren cac may.");
                return 0;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or IOException)
            {
                Console.Error.WriteLine($"error KYSO: khong thu hoi duoc: {ex.Message}");
                return 1;
            }
        }

        private static int KyBanPhatHanh(string tep)
        {
            // Publish phải gõ mật khẩu khóa: đóng hộp đăng nhập thì không ký
            using (var dangNhap = new Form_DangNhap())
                if (dangNhap.ShowDialog() != DialogResult.OK)
                {
                    Console.Error.WriteLine($"error KYSO: chua nhap mat khau, chua ky {tep}");
                    return 1;
                }
            try
            {
                int soThang = Module_ChungThu.CAC_THOI_HAN_THANG.Max();
                using var chungThuKy = Module_ChungThu.TaoChungThuKy(soThang);
                using var chungThuCapPhat = Module_ChungThu.NapCapPhatCongKhai();
                using var chungThuGoc = Module_ChungThu.NapGocCongKhai();
                bool coDau = Module_KySo.Ky(tep, chungThuKy, new[] { chungThuCapPhat, chungThuGoc }, true);
                // Tự kiểm tra lại tệp vừa ký bằng bộ xác minh độc lập: không hợp lệ thì Publish báo lỗi
                var ghim = new[] { Module_ChungThu.BamKhoaCongKhai(chungThuGoc) };
                TrangThaiKy ketQuaKiemTra = Module_XacMinh.KiemTra(tep, ghim);
                if (ketQuaKiemTra != TrangThaiKy.HopLe)
                    throw new InvalidOperationException($"Tệp vừa ký không qua kiểm tra lại ({ketQuaKiemTra})");
                if (Module_ChungThu.TimThuMucKhoa() is string thuMucKhoa)
                    Module_ChungThu.GhiNhatKyCapPhat(thuMucKhoa, tep, chungThuKy);
                string ghiChu = coDau
                    ? "co dau thoi gian"
                    : $"KHONG co dau thoi gian, hieu luc den {chungThuKy.NotAfter:dd/MM/yyyy}";
                Console.WriteLine($"Da ky so ban phat hanh ({ghiChu}): {tep}");
                return 0;
            }
            catch (Exception ex) when (ex is InvalidOperationException or CryptographicException or IOException
                or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
            {
                Console.Error.WriteLine($"error KYSO: khong ky duoc ban phat hanh {tep}: {ex.Message}");
                return 1;
            }
        }
    }
}
