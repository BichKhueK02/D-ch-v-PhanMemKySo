using System.ComponentModel;
using System.Formats.Asn1;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using System.Text;

namespace PhanMemKySo
{
    internal enum TrangThaiCai { ChuaCai, TaiKhoan, ToanMay }

    /// <summary>
    /// Hệ thống chứng thư ba tầng tự cấp:
    ///   Gốc (RSA-4096, 20 năm)  →  Cấp phát mã (RSA-4096, 6 năm)  →  Chứng thư ký (RSA-3072, 6–36 tháng, mỗi lần ký một cái).
    /// - Khóa GỐC chỉ nằm ở tệp .pfx cất ngoại tuyến (USB), KHÔNG đóng vào exe; chỉ dùng khi tạo hệ thống hoặc thu hồi chứng thư cấp phát.
    /// - Khóa CẤP PHÁT đóng trong exe, mã hóa bằng mật khẩu người phát triển; dùng hằng ngày để cấp chứng thư ký.
    /// - Chứng thư ký chỉ có quyền ký mã; mất khóa cấp phát thì thu hồi bằng khóa gốc, không phải đổi gốc ở các máy.
    /// Việc cài vào Windows chỉ chạy khi người dùng bấm nút; không gọi certutil/script, không tự xin quyền quản trị.
    /// </summary>
    internal static class Module_ChungThu
    {
        public static readonly int[] CAC_THOI_HAN_THANG = { 6, 12, 24, 36 };

        private const string HO_TEN = "Le Trung Kien";
        private const string TO_CHUC = "PhanMemThiDua2026";
        private const string TEN_GOC = "PhanMemThiDua2026 - Chung thu goc";
        private const string TEN_CAP_PHAT = "PhanMemThiDua2026 - Cap phat chung thu ky ma";
        public const string DIEN_THOAI = "0975287973";
        public const string EMAIL = "tramnamcodon535@gmail.com";
        private const string OID_KY_MA = "1.3.6.1.5.5.7.3.3";

        public const int DO_DAI_MAT_KHAU = 12;
        private const int SO_VONG_BAM_CAP_PHAT = 600_000;
        private const int SO_VONG_BAM_GOC = 1_000_000;

        // Tên tài nguyên đóng trong exe (xuất phát từ thư mục KhoaKy lúc build)
        internal const string TN_GOC_CER = "GocCongKhai.cer";
        internal const string TN_CAP_PHAT_CER = "CapPhatCongKhai.cer";
        internal const string TN_CAP_PHAT_PFX = "CapPhat.pfx";
        internal const string TN_THU_HOI_GOC = "ThuHoiGoc.crl";
        internal const string TN_DANH_SACH_THU_HOI = "DanhSachThuHoi.txt";
        internal const string TEP_GHIM = "GhimKhoaGoc.txt";

        /// <summary>Chỉ dùng khi thử: đọc dữ liệu từ thư mục này thay vì tài nguyên của exe.</summary>
        internal static string? ThuMucThu { get; set; }

        private static string? _matKhauKhoa;

        // ---------- Tạo hệ thống chứng thư (làm một lần trên máy phát triển) ----------

        /// <summary>Đã có hệ thống chứng thư đóng kèm hay chưa.</summary>
        public static bool CoHeThong()
        {
            try { _ = DocTaiNguyen(TN_CAP_PHAT_PFX); return true; }
            catch (InvalidOperationException) { return false; }
        }

        /// <summary>
        /// Tạo gốc + cấp phát. Ghi vào thuMucKhoa: chứng thư công khai, khóa cấp phát đã mã hóa, danh sách thu hồi, giá trị ghim.
        /// Khóa gốc ghi riêng ra tepKhoaGoc (nên là USB cất riêng).
        /// </summary>
        public static void TaoHeThong(string thuMucKhoa, string matKhauCapPhat, string matKhauGoc, string tepKhoaGoc)
        {
            if (matKhauCapPhat.Length < DO_DAI_MAT_KHAU || matKhauGoc.Length < DO_DAI_MAT_KHAU)
                throw new ArgumentException($"Mật khẩu phải có ít nhất {DO_DAI_MAT_KHAU} ký tự.");
            if (matKhauCapPhat == matKhauGoc)
                throw new ArgumentException("Hai mật khẩu phải khác nhau.");
            Directory.CreateDirectory(thuMucKhoa);
            string tepCapPhat = Path.Combine(thuMucKhoa, TN_CAP_PHAT_PFX);
            if (File.Exists(tepCapPhat) || File.Exists(tepKhoaGoc))
                throw new IOException("Đã có khóa; hãy chuyển khóa cũ đi nơi khác trước khi tạo hệ thống mới.");

            DateTimeOffset bayGio = DateTimeOffset.Now;

            using var khoaGoc = RSA.Create(4096);
            var yeuCauGoc = new CertificateRequest(Ten(TEN_GOC), khoaGoc, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            yeuCauGoc.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, true, 1, true));
            yeuCauGoc.CertificateExtensions.Add(new X509KeyUsageExtension(
                X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
            yeuCauGoc.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(yeuCauGoc.PublicKey, false));
            using X509Certificate2 goc = yeuCauGoc.CreateSelfSigned(bayGio.AddMinutes(-5), bayGio.AddYears(20));

            using var khoaCapPhat = RSA.Create(4096);
            var yeuCauCapPhat = new CertificateRequest(Ten(TEN_CAP_PHAT), khoaCapPhat, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            yeuCauCapPhat.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, true, 0, true));
            yeuCauCapPhat.CertificateExtensions.Add(new X509KeyUsageExtension(
                X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
            // Cấp phát chỉ được cấp chứng thư ký mã: Windows giới hạn cả chuỗi theo mục dùng này
            yeuCauCapPhat.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { new Oid(OID_KY_MA) }, false));
            yeuCauCapPhat.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(yeuCauCapPhat.PublicKey, false));
            yeuCauCapPhat.CertificateExtensions.Add(X509AuthorityKeyIdentifierExtension.CreateFromCertificate(goc, true, false));
            using X509Certificate2 capPhatKhongKhoa = yeuCauCapPhat.Create(goc, bayGio.AddMinutes(-5), bayGio.AddYears(6), SoSeriNgauNhien());
            using X509Certificate2 capPhat = capPhatKhongKhoa.CopyWithPrivateKey(khoaCapPhat);

            byte[] crlGoc = new CertificateRevocationListBuilder().Build(goc, BigInteger.One,
                bayGio.AddYears(10), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

            // Kiểm tra chuỗi trước khi ghi bất cứ thứ gì
            using (var chuoi = new X509Chain())
            {
                chuoi.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
                chuoi.ChainPolicy.CustomTrustStore.Add(goc);
                chuoi.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                if (!chuoi.Build(capPhat)) throw new CryptographicException("Chuỗi chứng thư vừa tạo không hợp lệ");
            }

            string tepGocTam = tepKhoaGoc + ".tam";
            try
            {
                File.WriteAllBytes(tepGocTam, goc.ExportPkcs12(
                    new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, SO_VONG_BAM_GOC), matKhauGoc));
                File.WriteAllBytes(tepCapPhat, capPhat.ExportPkcs12(
                    new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, SO_VONG_BAM_CAP_PHAT), matKhauCapPhat));
                File.Move(tepGocTam, tepKhoaGoc);
            }
            finally { if (File.Exists(tepGocTam)) File.Delete(tepGocTam); }

            File.WriteAllBytes(Path.Combine(thuMucKhoa, TN_GOC_CER), goc.Export(X509ContentType.Cert));
            File.WriteAllBytes(Path.Combine(thuMucKhoa, TN_CAP_PHAT_CER), capPhat.Export(X509ContentType.Cert));
            File.WriteAllBytes(Path.Combine(thuMucKhoa, TN_THU_HOI_GOC), crlGoc);
            File.WriteAllText(Path.Combine(thuMucKhoa, TN_DANH_SACH_THU_HOI),
                "# Danh sách chứng thư ký bị thu hồi. Dòng đầu là số phiên bản; mỗi dòng sau: SốSeri;Ngày\nversion=1\n", new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(thuMucKhoa, TEP_GHIM),
                "Dán giá trị này vào GHIM_KHOA_GOC của Module_KiemTraChuKy.cs (phần mềm thi đua):\n" +
                BamKhoaCongKhai(goc) + "\n\n" +
                $"Chứng thư gốc: {goc.Thumbprint}  (đến {goc.NotAfter:dd/MM/yyyy})\n" +
                $"Chứng thư cấp phát: {capPhat.Thumbprint}  (đến {capPhat.NotAfter:dd/MM/yyyy})\n", new UTF8Encoding(false));
        }

        private static X500DistinguishedName Ten(string cn)
        {
            var ten = new X500DistinguishedNameBuilder();
            ten.AddCommonName(cn);
            ten.AddOrganizationName(TO_CHUC);
            ten.AddCountryOrRegion("VN");
            return ten.Build();
        }

        /// <summary>Số seri dương, ngẫu nhiên, 16 byte.</summary>
        private static byte[] SoSeriNgauNhien()
        {
            byte[] seri = RandomNumberGenerator.GetBytes(16);
            seri[0] = (byte)((seri[0] & 0x7F) | 0x10);
            return seri;
        }

        /// <summary>SHA-256 của khóa công khai (SPKI): không đổi khi cấp lại chứng thư gốc với cùng khóa.</summary>
        internal static string BamKhoaCongKhai(X509Certificate2 chungThu) =>
            Convert.ToHexString(SHA256.HashData(chungThu.PublicKey.ExportSubjectPublicKeyInfo()));

        // ---------- Đăng nhập: mật khẩu mở khóa cấp phát ----------

        /// <summary>Mật khẩu đúng khi mở được khóa cấp phát đóng kèm.</summary>
        public static bool MoKhoa(string matKhau)
        {
            try
            {
                using var khoa = NapPfx(DocTaiNguyen(TN_CAP_PHAT_PFX), matKhau);
                if (!khoa.HasPrivateKey) return false;
                _matKhauKhoa = matKhau;
                return true;
            }
            catch (CryptographicException) { return false; }
        }

        private static X509Certificate2 NapCapPhatCoKhoa() => NapPfx(
            DocTaiNguyen(TN_CAP_PHAT_PFX),
            _matKhauKhoa ?? throw new InvalidOperationException("Chưa đăng nhập"));

        /// <summary>Số vòng băm của khóa lớn hơn giới hạn mặc định của .NET (300.000), nên nới giới hạn đúng bằng mức đã dùng khi tạo.</summary>
        private static X509Certificate2 NapPfx(byte[] goi, string matKhau)
        {
            var gioiHan = new Pkcs12LoaderLimits
            {
                MacIterationLimit = SO_VONG_BAM_GOC,
                IndividualKdfIterationLimit = SO_VONG_BAM_GOC,
                TotalKdfIterationLimit = SO_VONG_BAM_GOC * 2
            };
            return X509CertificateLoader.LoadPkcs12(goi, matKhau, X509KeyStorageFlags.EphemeralKeySet, gioiHan);
        }

        public static X509Certificate2 NapGocCongKhai() => X509CertificateLoader.LoadCertificate(DocTaiNguyen(TN_GOC_CER));

        public static X509Certificate2 NapCapPhatCongKhai() => X509CertificateLoader.LoadCertificate(DocTaiNguyen(TN_CAP_PHAT_CER));

        // ---------- Cấp chứng thư ký ----------

        /// <summary>
        /// Chứng thư dùng để ký, có khóa riêng, do khóa cấp phát cấp, hạn đúng số tháng chọn tính từ bây giờ.
        /// Windows giữ khóa tạm trong hồ sơ người dùng và xóa khi Dispose.
        /// </summary>
        public static X509Certificate2 TaoChungThuKy(int soThang)
        {
            if (!CAC_THOI_HAN_THANG.Contains(soThang)) throw new ArgumentOutOfRangeException(nameof(soThang));
            using X509Certificate2 capPhat = NapCapPhatCoKhoa();

            using var khoa = RSA.Create(3072);
            var yeuCau = new CertificateRequest(Ten(HO_TEN), khoa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            yeuCau.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
            yeuCau.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
            yeuCau.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { new Oid(OID_KY_MA) }, false));
            yeuCau.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(yeuCau.PublicKey, false));
            yeuCau.CertificateExtensions.Add(X509AuthorityKeyIdentifierExtension.CreateFromCertificate(capPhat, true, false));

            DateTimeOffset bayGio = DateTimeOffset.Now;
            DateTimeOffset het = bayGio.AddMonths(soThang);
            DateTimeOffset gioiHan = new DateTimeOffset(capPhat.NotAfter).AddDays(-1);
            if (het > gioiHan) het = gioiHan; // không vượt hạn của chứng thư cấp phát
            using X509Certificate2 con = yeuCau.Create(capPhat, bayGio.AddMinutes(-5), het, SoSeriNgauNhien());
            using X509Certificate2 coKhoa = con.CopyWithPrivateKey(khoa);

            // Chức năng ký của Windows cần khóa nằm trong kho khóa, không dùng được khóa chỉ có trong bộ nhớ
            string matKhauTam = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
            byte[] goi = coKhoa.ExportPkcs12(Pkcs12ExportPbeParameters.Pbes2Aes256Sha256, matKhauTam);
            return X509CertificateLoader.LoadPkcs12(goi, matKhauTam, X509KeyStorageFlags.DefaultKeySet);
        }

        // ---------- Danh sách thu hồi ----------

        internal sealed record MucThuHoi(string SoSeri, DateTime Ngay);

        /// <summary>Đọc danh sách chứng thư ký bị thu hồi (đóng trong exe). Số phiên bản tăng mỗi lần thu hồi thêm.</summary>
        internal static (int PhienBan, List<MucThuHoi> Muc) DocDanhSachThuHoi() =>
            PhanTichDanhSachThuHoi(Encoding.UTF8.GetString(DocTaiNguyen(TN_DANH_SACH_THU_HOI)));

        internal static (int PhienBan, List<MucThuHoi> Muc) PhanTichDanhSachThuHoi(string noiDung)
        {
            int phienBan = 1;
            var muc = new List<MucThuHoi>();
            foreach (string dong in noiDung.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (dong.StartsWith('#')) continue;
                if (dong.StartsWith("version=", StringComparison.Ordinal))
                {
                    phienBan = int.Parse(dong.AsSpan(8), CultureInfo.InvariantCulture);
                    continue;
                }
                string[] phan = dong.Split(';');
                muc.Add(new MucThuHoi(phan[0].ToUpperInvariant(),
                    phan.Length > 1 && DateTime.TryParse(phan[1], CultureInfo.InvariantCulture, DateTimeStyles.None, out var ngay)
                        ? ngay : DateTime.Today));
            }
            return (phienBan, muc);
        }

        /// <summary>Máy phát triển: thêm một chứng thư ký vào danh sách thu hồi (tệp trong KhoaKy), tăng phiên bản.</summary>
        public static void ThuHoiChungThuKy(string thuMucKhoa, string soSeri)
        {
            soSeri = soSeri.Trim().Replace(" ", "").ToUpperInvariant();
            if (soSeri.Length < 2 || soSeri.Length % 2 != 0 || !soSeri.All(Uri.IsHexDigit))
                throw new ArgumentException("Số seri phải là chuỗi hex có số ký tự chẵn.");
            string tep = Path.Combine(thuMucKhoa, TN_DANH_SACH_THU_HOI);
            var (phienBan, muc) = PhanTichDanhSachThuHoi(File.ReadAllText(tep));
            if (muc.Any(m => m.SoSeri == soSeri)) return;
            var sb = new StringBuilder("# Danh sách chứng thư ký bị thu hồi. Dòng đầu là số phiên bản; mỗi dòng sau: SốSeri;Ngày\n");
            sb.Append("version=").Append(phienBan + 1).Append('\n');
            foreach (var m in muc) sb.Append(m.SoSeri).Append(';').Append(m.Ngay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append('\n');
            sb.Append(soSeri).Append(';').Append(DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append('\n');
            File.WriteAllText(tep, sb.ToString(), new UTF8Encoding(false));
        }

        /// <summary>Danh sách thu hồi của khóa cấp phát, ký mới mỗi lần dùng; số hiệu = phiên bản danh sách.</summary>
        internal static byte[] TaoDanhSachThuHoiCapPhat()
        {
            var (phienBan, muc) = DocDanhSachThuHoi();
            using X509Certificate2 capPhat = NapCapPhatCoKhoa();
            var xayDung = new CertificateRevocationListBuilder();
            foreach (var m in muc)
                xayDung.AddEntry(Convert.FromHexString(m.SoSeri), new DateTimeOffset(m.Ngay), X509RevocationReason.KeyCompromise);
            return xayDung.Build(capPhat, new BigInteger(phienBan), DateTimeOffset.UtcNow.AddYears(1), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        }

        // ---------- Nhật ký cấp chứng thư (chỉ máy phát triển, khi đóng gói bản phát hành) ----------

        public static void GhiNhatKyCapPhat(string thuMucKhoa, string tep, X509Certificate2 chungThuKy)
        {
            string bam = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(tep)));
            string dong = string.Join(';', DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                chungThuKy.SerialNumber, chungThuKy.Thumbprint, chungThuKy.NotAfter.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                Path.GetFileName(tep), bam);
            File.AppendAllText(Path.Combine(thuMucKhoa, "NhatKyCapChungThu.csv"), dong + Environment.NewLine, new UTF8Encoding(false));
        }

        /// <summary>Tìm thư mục KhoaKy từ thư mục bin đi ngược lên (chỉ có ở máy phát triển).</summary>
        public static string? TimThuMucKhoa()
        {
            for (var thuMuc = new DirectoryInfo(AppContext.BaseDirectory); thuMuc != null; thuMuc = thuMuc.Parent)
            {
                string khoa = Path.Combine(thuMuc.FullName, "KhoaKy");
                if (Directory.Exists(khoa) || File.Exists(Path.Combine(thuMuc.FullName, "PhanMemKySo.csproj")))
                    return khoa;
            }
            return null;
        }

        private static byte[] DocTaiNguyen(string ten)
        {
            if (ThuMucThu != null)
            {
                string tep = Path.Combine(ThuMucThu, ten);
                return File.Exists(tep) ? File.ReadAllBytes(tep) : throw new InvalidOperationException("Thiếu dữ liệu đóng kèm: " + ten);
            }
            using Stream nguon = typeof(Module_ChungThu).Assembly.GetManifestResourceStream(ten)
                ?? throw new InvalidOperationException("Thiếu dữ liệu đóng kèm: " + ten);
            using var dem = new MemoryStream();
            nguon.CopyTo(dem);
            return dem.ToArray();
        }

        // ---------- Xuất bộ cài đặt cho máy khác / chính sách nhóm ----------

        /// <summary>Ghi chứng thư công khai và danh sách thu hồi (không có khóa riêng) để triển khai.</summary>
        public static void XuatBoCaiDat(string thuMuc)
        {
            File.WriteAllBytes(Path.Combine(thuMuc, "1_ChungThuGoc.cer"), DocTaiNguyen(TN_GOC_CER));
            File.WriteAllBytes(Path.Combine(thuMuc, "2_ChungThuCapPhat.cer"), DocTaiNguyen(TN_CAP_PHAT_CER));
            File.WriteAllBytes(Path.Combine(thuMuc, "3_ThuHoiGoc.crl"), DocTaiNguyen(TN_THU_HOI_GOC));
            File.WriteAllBytes(Path.Combine(thuMuc, "4_ThuHoiCapPhat.crl"), TaoDanhSachThuHoiCapPhat());
            using X509Certificate2 goc = NapGocCongKhai();
            File.WriteAllText(Path.Combine(thuMuc, "Doc_Truoc.txt"),
                "BỘ CÀI ĐẶT CHỨNG THƯ SỐ PHẦN MỀM THI ĐUA (chỉ chứa phần công khai, không có khóa ký)\n\n" +
                $"Dấu vân tay chứng thư gốc (SHA-1): {goc.Thumbprint}\n" +
                $"Dấu vân tay khóa công khai (SHA-256): {BamKhoaCongKhai(goc)}\n\n" +
                "Hãy đối chiếu hai dòng trên với giá trị nhà phát triển đưa riêng trước khi cài.\n\n" +
                "Cài cho từng máy: nhấp đúp 1_ChungThuGoc.cer → Install Certificate → Local Machine → \"Trusted Root Certification Authorities\".\n" +
                "Triển khai cho cả cơ quan (Group Policy): Computer Configuration → Policies → Windows Settings → Security Settings → " +
                "Public Key Policies:\n" +
                "  • Trusted Root Certification Authorities: nhập 1_ChungThuGoc.cer\n" +
                "  • Intermediate Certification Authorities: nhập 2_ChungThuCapPhat.cer và hai tệp .crl\n" +
                "  • Trusted Publishers: nhập chứng thư ký (đọc từ một tệp đã ký) nếu chính sách yêu cầu\n" +
                "Với phần mềm diệt virus (Kaspersky, Bkav…): thêm tệp/thư mục phần mềm vào vùng tin cậy theo chính sách đơn vị " +
                "và gửi tệp đã ký về hãng để xác nhận sạch.\n", new UTF8Encoding(false));
        }

        // ---------- Cài vào máy ----------

        public static bool LaQuanTri()
        {
            using var danhTinh = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(danhTinh).IsInRole(WindowsBuiltInRole.Administrator);
        }

        public static TrangThaiCai DocTrangThaiCai()
        {
            if (DaCai(StoreLocation.LocalMachine)) return TrangThaiCai.ToanMay;
            // Kho của tài khoản được Windows gộp thêm các mục đã cài cho toàn máy
            return DaCai(StoreLocation.CurrentUser) ? TrangThaiCai.TaiKhoan : TrangThaiCai.ChuaCai;
        }

        /// <summary>
        /// Gốc → "Trusted Root"; chứng thư cấp phát + hai danh sách thu hồi → "Intermediate Certification Authorities".
        /// Nhờ danh sách thu hồi, Windows kiểm tra được chứng thư đã bị thu hồi mà không cần mạng.
        /// Đang chạy quyền quản trị thì cài cho toàn máy; ngược lại cài cho tài khoản này và Windows tự hỏi lại
        /// (bấm "No" sẽ phát sinh CryptographicException, không có gì được cài).
        /// </summary>
        public static void Cai()
        {
            StoreLocation noi = LaQuanTri() ? StoreLocation.LocalMachine : StoreLocation.CurrentUser;
            using X509Certificate2 goc = NapGocCongKhai();
            using X509Certificate2 capPhat = NapCapPhatCongKhai();
            byte[] crlCapPhat = TaoDanhSachThuHoiCapPhat();
            using (var khoGoc = new X509Store(StoreName.Root, noi))
            {
                khoGoc.Open(OpenFlags.ReadWrite);
                khoGoc.Add(goc);
            }
            using var khoTrungGian = new X509Store(StoreName.CertificateAuthority, noi);
            khoTrungGian.Open(OpenFlags.ReadWrite);
            khoTrungGian.Add(capPhat);
            foreach (byte[] crl in new[] { DocTaiNguyen(TN_THU_HOI_GOC), crlCapPhat })
                if (!CertAddEncodedCRLToStore(khoTrungGian.StoreHandle, MA_HOA_X509, crl, crl.Length, THEM_HOAC_THAY, IntPtr.Zero))
                    throw new Win32Exception();
        }

        private static bool DaCai(StoreLocation noi)
        {
            using X509Certificate2 goc = NapGocCongKhai();
            using X509Certificate2 capPhat = NapCapPhatCongKhai();
            using var khoGoc = new X509Store(StoreName.Root, noi);
            khoGoc.Open(OpenFlags.ReadOnly);
            if (khoGoc.Certificates.Find(X509FindType.FindByThumbprint, goc.Thumbprint, false).Count == 0) return false;
            using var khoTrungGian = new X509Store(StoreName.CertificateAuthority, noi);
            khoTrungGian.Open(OpenFlags.ReadOnly);
            if (khoTrungGian.Certificates.Find(X509FindType.FindByThumbprint, capPhat.Thumbprint, false).Count == 0) return false;
            return CoDanhSachThuHoi(khoTrungGian.StoreHandle, capPhat.SubjectName.RawData, DocDanhSachThuHoi().PhienBan);
        }

        /// <summary>Kho có danh sách thu hồi do chứng thư cấp phát phát hành, số hiệu không thấp hơn phiên bản yêu cầu.</summary>
        private static bool CoDanhSachThuHoi(IntPtr kho, byte[] tenNguoiPhatHanh, int phienBanToiThieu)
        {
            IntPtr muc = IntPtr.Zero;
            // CertEnumCRLsInStore tự giải phóng mục trước đó; mục cuối giải phóng khi thoát sớm
            while ((muc = CertEnumCRLsInStore(kho, muc)) != IntPtr.Zero)
            {
                var thongTin = Marshal.PtrToStructure<CRL_CONTEXT>(muc);
                var du = new byte[thongTin.cbCrlEncoded];
                Marshal.Copy(thongTin.pbCrlEncoded, du, 0, du.Length);
                try
                {
                    var (nguoiPhatHanh, soHieu) = DocThongTinCrl(du);
                    if (!nguoiPhatHanh.AsSpan().SequenceEqual(tenNguoiPhatHanh) || soHieu < phienBanToiThieu) continue;
                    CertFreeCRLContext(muc);
                    return true;
                }
                catch (Exception ex) when (ex is AsnContentException or CryptographicException) { }
            }
            return false;
        }

        internal static (byte[] NguoiPhatHanh, BigInteger SoHieu) DocThongTinCrl(byte[] der)
        {
            CertificateRevocationListBuilder.Load(der, out BigInteger soHieu);
            var bangDoc = new AsnReader(der, AsnEncodingRules.DER).ReadSequence().ReadSequence();
            if (bangDoc.PeekTag() == Asn1Tag.Integer) bangDoc.ReadEncodedValue(); // phiên bản
            bangDoc.ReadEncodedValue();                                          // thuật toán ký
            return (bangDoc.ReadEncodedValue().ToArray(), soHieu);              // tên người phát hành
        }

        private const uint MA_HOA_X509 = 1;      // X509_ASN_ENCODING
        private const uint THEM_HOAC_THAY = 3;   // CERT_STORE_ADD_REPLACE_EXISTING

        [StructLayout(LayoutKind.Sequential)]
        private struct CRL_CONTEXT
        {
            public uint dwCertEncodingType;
            public IntPtr pbCrlEncoded;
            public int cbCrlEncoded;
            public IntPtr pCrlInfo;
            public IntPtr hCertStore;
        }

        [DllImport("crypt32.dll", SetLastError = true)]
        private static extern bool CertAddEncodedCRLToStore(IntPtr hCertStore, uint dwCertEncodingType,
            byte[] pbCrlEncoded, int cbCrlEncoded, uint dwAddDisposition, IntPtr ppCrlContext);

        [DllImport("crypt32.dll", SetLastError = true)]
        private static extern IntPtr CertEnumCRLsInStore(IntPtr hCertStore, IntPtr pPrevCrlContext);

        [DllImport("crypt32.dll")]
        private static extern bool CertFreeCRLContext(IntPtr pCrlContext);
    }
}
