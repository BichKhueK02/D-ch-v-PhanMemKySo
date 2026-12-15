using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;

namespace PhanMemKySo
{
    /// <summary>
    /// Ký số tệp (Authenticode, SHA-256) bằng chức năng có sẵn của Windows: SignerSignEx2 trong mssign32.dll.
    /// Không cần signtool.exe, không chạy chương trình ngoài. Ký lại tệp đã ký sẽ thay chữ ký cũ.
    /// Có thể đóng dấu thời gian (RFC 3161, cần mạng): chữ ký vẫn hợp lệ sau khi chứng thư ký hết hạn.
    /// Không lấy được dấu thì vẫn ký, chữ ký khi đó hết hiệu lực đúng ngày chứng thư hết hạn.
    /// </summary>
    internal static class Module_KySo
    {
        /// <summary>Máy chủ dấu thời gian, thử lần lượt. Chỉ gửi đi mã băm của chữ ký, không gửi tệp.</summary>
        private static readonly string[] MAY_CHU_THOI_GIAN =
        {
            "http://timestamp.digicert.com",
            "http://timestamp.sectigo.com",
            "http://timestamp.acs.microsoft.com",
            "http://timestamp.globalsign.com/tsa/r6advanced1"
        };

        /// <summary>
        /// Ký tệp; trả về true nếu chữ ký có dấu thời gian.
        /// Ném InvalidOperationException kèm lời giải thích nếu không ký được.
        /// </summary>
        /// <param name="dinhKem">Chứng thư cấp phát và gốc (công khai) đính kèm vào chữ ký, để bên kiểm tra tự dựng được chuỗi.</param>
        public static bool Ky(string tep, X509Certificate2 chungThuKy, IReadOnlyList<X509Certificate2> dinhKem, bool dongDauThoiGian)
        {
            if (!File.Exists(tep)) throw new InvalidOperationException("Không tìm thấy tệp");
            if (new FileInfo(tep).IsReadOnly) throw new InvalidOperationException("Tệp đang đặt chỉ đọc");

            // Kho tạm trong bộ nhớ chứa chuỗi chứng thư, để đính kèm vào chữ ký
            IntPtr khoTam = CertOpenStore(new IntPtr(KHO_BO_NHO), 0, IntPtr.Zero, 0, IntPtr.Zero);
            if (khoTam == IntPtr.Zero) throw new Win32Exception();
            var vungNho = new List<IntPtr>();
            try
            {
                foreach (var chungThu in dinhKem.Prepend(chungThuKy))
                    if (!CertAddCertificateContextToStore(khoTam, chungThu.Handle, THEM_LUON, IntPtr.Zero))
                        throw new Win32Exception();

                IntPtr Cap<T>(T giaTri) where T : struct
                {
                    IntPtr o = Marshal.AllocHGlobal(Marshal.SizeOf<T>());
                    vungNho.Add(o);
                    Marshal.StructureToPtr(giaTri, o, false);
                    return o;
                }

                IntPtr tenTep = Marshal.StringToHGlobalUni(Path.GetFullPath(tep));
                vungNho.Add(tenTep);

                var doiTuong = new SIGNER_SUBJECT_INFO
                {
                    cbSize = (uint)Marshal.SizeOf<SIGNER_SUBJECT_INFO>(),
                    pdwIndex = Cap(0u),
                    dwSubjectChoice = DOI_TUONG_LA_TEP,
                    pSignerFileInfo = Cap(new SIGNER_FILE_INFO
                    {
                        cbSize = (uint)Marshal.SizeOf<SIGNER_FILE_INFO>(),
                        pwszFileName = tenTep
                    })
                };
                var nguoiKy = new SIGNER_CERT
                {
                    cbSize = (uint)Marshal.SizeOf<SIGNER_CERT>(),
                    dwCertChoice = CHUNG_THU_TU_KHO,
                    pCertStoreInfo = Cap(new SIGNER_CERT_STORE_INFO
                    {
                        cbSize = (uint)Marshal.SizeOf<SIGNER_CERT_STORE_INFO>(),
                        pSigningCert = chungThuKy.Handle,
                        dwCertPolicy = DINH_KEM_CA_KHO,
                        hCertStore = khoTam
                    })
                };
                var chuKy = new SIGNER_SIGNATURE_INFO
                {
                    cbSize = (uint)Marshal.SizeOf<SIGNER_SIGNATURE_INFO>(),
                    algidHash = BAM_SHA256
                };

                int KyMotLan(uint coThoiGian, IntPtr thuatToan, IntPtr mayChu) =>
                    SignerSignEx2(0, ref doiTuong, ref nguoiKy, ref chuKy, IntPtr.Zero, coThoiGian, thuatToan,
                        mayChu, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);

                bool coDauThoiGian = false;
                if (dongDauThoiGian)
                {
                    IntPtr thuatToan = Marshal.StringToHGlobalAnsi(OID_SHA256);
                    vungNho.Add(thuatToan);
                    foreach (string diaChi in MAY_CHU_THOI_GIAN)
                    {
                        IntPtr mayChu = Marshal.StringToHGlobalUni(diaChi);
                        vungNho.Add(mayChu);
                        if (KyMotLan(THOI_GIAN_RFC3161, thuatToan, mayChu) != 0) continue;
                        coDauThoiGian = true;
                        break;
                    }
                }
                // Không yêu cầu hoặc không lấy được dấu: ký thường (lỗi thật của tệp sẽ lộ ra ở đây)
                if (!coDauThoiGian)
                {
                    int ketQua = KyMotLan(0, IntPtr.Zero, IntPtr.Zero);
                    if (ketQua != 0) throw new InvalidOperationException(GiaiThich(ketQua));
                }
                GC.KeepAlive(chungThuKy);
                GC.KeepAlive(dinhKem);
                return coDauThoiGian;
            }
            finally
            {
                foreach (IntPtr o in vungNho) Marshal.FreeHGlobal(o);
                CertCloseStore(khoTam, 0);
            }
        }

        private static string GiaiThich(int maLoi) => unchecked((uint)maLoi) switch
        {
            0x800B0003 or 0x80070057 => "Loại tệp này không ký được",
            0x80070020 => "Tệp đang mở, hãy đóng lại rồi ký",
            0x80070005 => "Không có quyền ghi tệp",
            0x800700C1 => "Tệp hỏng hoặc không phải chương trình",
            _ => $"Lỗi 0x{maLoi:X8}: {Marshal.GetExceptionForHR(maLoi)?.Message}"
        };

        private const int KHO_BO_NHO = 2;             // CERT_STORE_PROV_MEMORY
        private const uint THEM_LUON = 4;             // CERT_STORE_ADD_ALWAYS
        private const uint DOI_TUONG_LA_TEP = 1;      // SIGNER_SUBJECT_FILE
        private const uint CHUNG_THU_TU_KHO = 2;      // SIGNER_CERT_STORE
        private const uint DINH_KEM_CA_KHO = 1;       // SIGNER_CERT_POLICY_STORE
        private const uint BAM_SHA256 = 0x0000800C;   // CALG_SHA_256
        private const uint THOI_GIAN_RFC3161 = 2;     // SIGNER_TIMESTAMP_RFC3161
        private const string OID_SHA256 = "2.16.840.1.101.3.4.2.1";

        [StructLayout(LayoutKind.Sequential)]
        private struct SIGNER_FILE_INFO { public uint cbSize; public IntPtr pwszFileName; public IntPtr hFile; }

        [StructLayout(LayoutKind.Sequential)]
        private struct SIGNER_SUBJECT_INFO
        {
            public uint cbSize; public IntPtr pdwIndex; public uint dwSubjectChoice; public IntPtr pSignerFileInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SIGNER_CERT_STORE_INFO
        {
            public uint cbSize; public IntPtr pSigningCert; public uint dwCertPolicy; public IntPtr hCertStore;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SIGNER_CERT
        {
            public uint cbSize; public uint dwCertChoice; public IntPtr pCertStoreInfo; public IntPtr hwnd;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SIGNER_SIGNATURE_INFO
        {
            public uint cbSize; public uint algidHash; public uint dwAttrChoice; public IntPtr pAttrAuthcode;
            public IntPtr psAuthenticated; public IntPtr psUnauthenticated;
        }

        [DllImport("mssign32.dll")]
        private static extern int SignerSignEx2(uint dwFlags, ref SIGNER_SUBJECT_INFO pSubjectInfo,
            ref SIGNER_CERT pSignerCert, ref SIGNER_SIGNATURE_INFO pSignatureInfo, IntPtr pProviderInfo,
            uint dwTimestampFlags, IntPtr pszTimestampAlgorithmOid, IntPtr pwszHttpTimeStamp, IntPtr psRequest,
            IntPtr pSipData, IntPtr ppSignerContext, IntPtr pCryptoPolicy, IntPtr pReserved);

        [DllImport("crypt32.dll", SetLastError = true)]
        private static extern IntPtr CertOpenStore(IntPtr lpszStoreProvider, uint dwEncodingType, IntPtr hCryptProv,
            uint dwFlags, IntPtr pvPara);

        [DllImport("crypt32.dll", SetLastError = true)]
        private static extern bool CertAddCertificateContextToStore(IntPtr hCertStore, IntPtr pCertContext,
            uint dwAddDisposition, IntPtr ppStoreContext);

        [DllImport("crypt32.dll")]
        private static extern bool CertCloseStore(IntPtr hCertStore, uint dwFlags);
    }
}
