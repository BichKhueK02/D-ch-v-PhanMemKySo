using System.ComponentModel;

namespace PhanMemKySo
{
    /// <summary>Cửa sổ hướng dẫn sử dụng.</summary>
    [DesignerCategory("Code")]
    internal sealed class Form_HuongDan : Form
    {
        private static readonly (string Muc, string NoiDung)[] CAC_PHAN =
        {
            ("Bắt đầu",
             "• Chỉ cần tệp PhanMemKySo.exe, chép sang máy nào cũng chạy (Windows 10 hoặc 11, bản 64-bit). " +
             "Không phải cài thêm gì, chứng thư số đã có sẵn bên trong.\n" +
             "• Nhập mật khẩu khóa ký, sai 3 lần phần mềm tự thoát. Quên mật khẩu thì không lấy lại được."),
            ("1. Ký số",
             "• Chọn thời gian ký: 6, 12, 24 hoặc 36 tháng, tính từ ngày bấm ký.\n" +
             "• Bấm \"Chọn tệp\" (chọn được nhiều tệp) hoặc kéo thả tệp, thư mục vào khung.\n" +
             "• Bấm \"KÝ SỐ\". Trạng thái hiện ở cuối mỗi dòng.\n" +
             "• Tệp đã có chữ ký sẽ được thay bằng chữ ký mới.\n" +
             "• Bấm dấu X ở cuối dòng để bỏ dòng đó. Danh sách không được lưu lại sau khi đóng phần mềm."),
            ("2. Cài chứng thư số vào máy",
             "• Bấm \"Cài chứng thư vào máy\". Mỗi máy chỉ cần cài một lần.\n" +
             "• Cài thường (cho tài khoản đang đăng nhập): Windows hỏi lại, bấm \"Yes\".\n" +
             "• Cài cho toàn bộ máy (nên dùng, để hộp hỏi quyền của Windows hiện tên nhà phát hành): đóng " +
             "phần mềm, nhấp chuột phải vào PhanMemKySo.exe, chọn \"Run as administrator\", rồi bấm cài.\n" +
             "• Máy của người dùng: bấm \"Xuất bộ cài đặt\", chép riêng thư mục vừa xuất sang và làm theo tệp Doc_Truoc.txt trong đó " +
             "(đối chiếu dấu vân tay với giá trị nhà phát triển đưa riêng). Cơ quan có Group Policy thì triển khai hàng loạt. Không chép phần mềm ký số sang."),
            ("3. Thời hạn của chữ ký",
             "• Nên để dấu \"Đóng dấu thời gian\" và máy có Internet: chữ ký vẫn hợp lệ sau ngày hết hạn đã chọn.\n" +
             "• Chữ ký không có dấu thời gian sẽ hết hiệu lực đúng ngày đó, cần ký lại và phát hành lại trước hạn.\n" +
             "• Ngày giờ trên máy phải đúng."),
            ("4. Khi ký không được",
             "• \"Tệp đang mở\": đóng chương trình đang dùng tệp đó.\n" +
             "• \"Không có quyền ghi\" hoặc \"chỉ đọc\": bỏ thuộc tính chỉ đọc, hoặc chép tệp ra thư mục khác.\n" +
             "• Ký được các tệp .exe, .dll, .msi, .cab, .ocx, .sys."),
            ("5. Giữ an toàn",
             "• Khóa GỐC không nằm trong phần mềm này mà cất ngoại tuyến (USB); mất khóa cấp phát thì dùng khóa gốc thu hồi.\n" +
             "• Tệp PhanMemKySo.exe chứa khóa cấp phát đã mã hóa bằng mật khẩu. Không đưa tệp này cho người khác và " +
             "không nói mật khẩu."),
            ("Liên hệ",
             $"Nhà phát triển: Le Trung Kien\nĐiện thoại: {Module_ChungThu.DIEN_THOAI}\nEmail: {Module_ChungThu.EMAIL}")
        };

        public Form_HuongDan()
        {
            SuspendLayout();
            Module_GiaoDien.ApDung(this, "Hướng dẫn sử dụng", new Size(600, 600));
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            ShowInTaskbar = false;

            var vanBan = new RichTextBox
            {
                Bounds = new Rectangle(16, 14, 536, 392),
                BorderStyle = BorderStyle.None,
                BackColor = Color.White,
                ReadOnly = true,
                ScrollBars = RichTextBoxScrollBars.Vertical,
                TabStop = false
            };
            var the = new TheTrang { Bounds = new Rectangle(16, 112, 568, 420) };
            the.Controls.Add(vanBan);
            var nutDong = new NutBoGoc("Đã hiểu", KieuNut.Chinh) { Bounds = new Rectangle(220, 544, 160, 42) };
            nutDong.Click += (_, _) => Close();
            AcceptButton = nutDong;
            CancelButton = nutDong;
            Controls.AddRange(new Control[]
            {
                new DauTrang("Hướng dẫn sử dụng", "Ký số phần mềm PhanMemThiDua2026")
                { Bounds = new Rectangle(0, 0, 600, 96) },
                the, nutDong
            });
            ResumeLayout(false);
            PerformLayout();

            // Nạp chữ sau khi bố cục xong để phông tiêu đề không bị đặt lại
            Load += (_, _) => NapNoiDung(vanBan);
        }

        private static void NapNoiDung(RichTextBox o)
        {
            using var chuMuc = new Font("Segoe UI Semibold", 11F);
            using var chuThuong = new Font("Segoe UI", 9.75F);
            foreach (var (muc, noiDung) in CAC_PHAN)
            {
                o.SelectionFont = chuMuc;
                o.SelectionColor = Module_GiaoDien.XanhDam;
                o.AppendText(muc + "\n");
                o.SelectionFont = chuThuong;
                o.SelectionColor = Module_GiaoDien.Chu;
                o.AppendText(noiDung + "\n\n");
            }
            o.Select(0, 0);
        }
    }
}
