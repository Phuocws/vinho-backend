using System.Net;
using vinho_backend.Application.Interfaces.Services.ThirdPartyServices;

namespace vinho_backend.Infrastructure.Services.Emails
{
	public class EmailTemplateService : IEmailTemplateService
	{
		private string WrapHtml(string preheader, string title, string bodyHtml)
		{
			// Bảng màu mới: Xanh lá cây - tượng trưng cho tài chính, sự tăng trưởng và an toàn.
			// Font chữ: Vẫn giữ font hệ thống để đảm bảo tính tương thích cao.
			// Thiết kế: Hiện đại, sạch sẽ và tập trung vào sự tin cậy.
			return $@"
            <!doctype html>
            <html>
            <head>
                <meta charset='utf-8'/>
                <meta name='viewport' content='width=device-width,initial-scale=1'/>
                <title>{WebUtility.HtmlEncode(title)}</title>
                <style>
                    @import url('https://fonts.googleapis.com/css2?family=Be+Vietnam+Pro:wght@400;600;700&display=swap');
                    body {{ 
                        margin:0; 
                        padding:0; 
                        font-family: 'Be Vietnam Pro', 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; 
                        background-color:#f8f9fa; 
                        color:#343a40; 
                    }}
                    .container {{ 
                        max-width:600px; 
                        margin:40px auto; 
                        background:#ffffff; 
                        border-radius:12px; 
                        overflow:hidden; 
                        border: 1px solid #dee2e6;
                        box-shadow:0 10px 30px rgba(0,0,0,0.07); 
                    }}
                    .header {{ 
                        background: linear-gradient(135deg, #10B981 0%, #34D399 100%); 
                        color:#ffffff; 
                        padding:32px; 
                        text-align:center; 
                    }}
                    .logo {{ 
                        font-size:30px; 
                        font-weight:700; 
                        margin:0;
                        display: flex;
                        align-items: center;
                        justify-content: center;
                        gap: 12px;
                    }}
                    .logo-icon {{
                        width: 36px;
                        height: 36px;
                    }}
                    .content {{ 
                        padding:40px; 
                        line-height:1.7; 
                        font-size:16px; 
                    }}
                    .greeting {{ 
                        margin:0 0 20px 0; 
                        font-size:24px; 
                        font-weight:600; 
                        color:#212529; 
                    }}
                    .message {{ 
                        margin:20px 0; 
                        color:#495057; 
                    }}
                    .button {{ 
                        display:inline-block; 
                        background: linear-gradient(135deg, #10B981 0%, #34D399 100%); 
                        color:#ffffff !important; 
                        padding:14px 32px; 
                        border-radius:8px; 
                        text-decoration:none; 
                        font-weight:600; 
                        font-size:16px; 
                        box-shadow:0 8px 20px rgba(16,185,129,0.25); 
                        transition: all 0.3s ease;
                        border: none;
                    }}
                    .button:hover {{ 
                        transform:translateY(-2px); 
                        box-shadow:0 12px 25px rgba(16,185,129,0.35); 
                        text-decoration: none;
                    }}
                    .small {{ 
                        font-size:14px; 
                        color:#6c757d; 
                    }}
                    .footer {{ 
                        background:#f8f9fa; 
                        padding:32px 40px; 
                        font-size:13px; 
                        color:#6c757d; 
                        text-align:center; 
                        border-top:1px solid #dee2e6; 
                    }}
                    .footer-brand {{ 
                        font-weight:600; 
                        color:#495057; 
                        margin-bottom:8px; 
                    }}
                    .preheader {{ 
                        display:none !important; 
                        visibility:hidden; 
                        opacity:0; 
                        color:transparent; 
                        height:0; 
                        width:0; 
                    }}
                    .divider {{ 
                        height:1px; 
                        background-color:#e9ecef; 
                        margin:32px 0; 
                    }}
                    .info-box {{
                        background-color: #f8f9fa;
                        border-left: 4px solid #10B981;
                        padding: 20px;
                        margin: 24px 0;
                        border-radius: 0 8px 8px 0;
                    }}
                    a {{ 
                        color:#10B981; 
                        text-decoration:none; 
                        font-weight: 600;
                    }}
                    a:hover {{ 
                        text-decoration:underline; 
                    }}
                </style>
            </head>
            <body>
                <span class='preheader'>{WebUtility.HtmlEncode(preheader)}</span>
                <div class='container'>
                    <div class='header'>
                        <h1 class='logo'>
                            <svg class='logo-icon' xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' fill='white'>
                                <path d='M21.382 6.447A2.003 2.003 0 0 0 20 6H4c-.734 0-1.398.402-1.732 1.028L.382 10.447a1.996 1.996 0 0 0 0 1.106l1.886 3.419A2.003 2.003 0 0 0 4 16h16c.734 0 1.398-.402 1.732-1.028l1.886-3.419a1.996 1.996 0 0 0 0-1.106l-1.886-3.419ZM4 8h16a1 1 0 0 1 .866.514l1.428 2.592H1.706l1.428-2.592A1 1 0 0 1 4 8Zm0 6.002V14h16v.002l-1.428-2.588H3.428L2 14.002Z'/><path d='M12 11a1 1 0 1 0 0 2 1 1 0 0 0 0-2z'/>
                            </svg>
                            Ví Nhỏ
                        </h1>
                    </div>
                    <div class='content'>
                        {bodyHtml}
                    </div>
                    <div class='footer'>
                        <p class='footer-brand'>Ví Nhỏ</p>
                        <p>Quản lý chi tiêu thông minh, vững bước tương lai tài chính.</p>
                        <div class='divider' style='margin:16px auto; max-width:150px;'></div>
                        <p class='small'>Nếu bạn không thực hiện yêu cầu này, vui lòng bỏ qua email. Bảo mật tài khoản của bạn là ưu tiên hàng đầu của chúng tôi.</p>
                    </div>
                </div>
            </body>
            </html>";
		}

		/// <summary>
		/// Template email xác thực đăng ký tài khoản mới.
		/// </summary>
		/// <param name="username">Tên người dùng.</param>
		/// <param name="verifyUrl">URL để xác thực.</param>
		/// <returns>Chuỗi HTML của email đăng ký.</returns>
		public string GetRegisterTemplate(string username, string verifyUrl)
		{
			var safeUsername = WebUtility.HtmlEncode(username);
			var safeVerifyUrl = WebUtility.HtmlEncode(verifyUrl);

			var body = $@"
                <h2 class='greeting'>Chào mừng bạn đến với Ví Nhỏ, {safeUsername}!</h2>
                <p class='message'>Cảm ơn bạn đã tin tưởng lựa chọn Ví Nhỏ làm người bạn đồng hành trên hành trình quản lý tài chính cá nhân. Chỉ còn một bước nữa để bắt đầu kiểm soát chi tiêu của mình.</p>
                <p class='message'>Để kích hoạt tài khoản và bảo mật thông tin, vui lòng nhấn vào nút bên dưới để xác thực địa chỉ email của bạn.</p>
                <div style='text-align:center; margin:32px 0;'>
                    <a class='button' href='{safeVerifyUrl}'>Xác thực Email & Bắt đầu</a>
                </div>
                <div class='info-box'>
                    <p style='margin:0;'><strong>Sau khi xác thực, bạn có thể:</strong></p>
                    <ul style='padding-left: 20px; margin-top: 12px; color: #495057;'>
                        <li>Ghi chép và theo dõi mọi khoản chi tiêu, thu nhập.</li>
                        <li>Sử dụng AI để tự động phân loại giao dịch.</li>
                        <li>Đặt ngân sách, tạo mục tiêu tiết kiệm.</li>
                        <li>Xem báo cáo trực quan về tình hình tài chính.</li>
                    </ul>
                </div>
                <p class='small' style='margin-top:24px;'>Nếu gặp sự cố với nút bấm, bạn có thể sao chép và dán liên kết sau vào trình duyệt:</p>
                <p class='small' style='word-break:break-all; background:#f1f3f5; padding:12px; border-radius:6px;'><a href='{safeVerifyUrl}'>{safeVerifyUrl}</a></p>";

			return WrapHtml("Chào mừng đến Ví Nhỏ — Vui lòng xác thực email", "Xác thực email cho tài khoản Ví Nhỏ", body);
		}

		/// <summary>
		/// Template email hướng dẫn đặt lại mật khẩu.
		/// </summary>
		/// <param name="username">Tên người dùng.</param>
		/// <param name="resetUrl">URL để đặt lại mật khẩu.</param>
		/// <returns>Chuỗi HTML của email quên mật khẩu.</returns>
		public string GetForgotPasswordTemplate(string username, string resetUrl)
		{
			var safeUsername = WebUtility.HtmlEncode(username);
			var safeResetUrl = WebUtility.HtmlEncode(resetUrl);

			var body = $@"
                <h2 class='greeting'>Xin chào {safeUsername},</h2>
                <p class='message'>Chúng tôi đã nhận được yêu cầu đặt lại mật khẩu cho tài khoản Ví Nhỏ của bạn. Nếu đây là bạn, hãy nhấn vào nút bên dưới để tạo mật khẩu mới.</p>
                <p class='message'>Vì lý do bảo mật, liên kết này sẽ chỉ có hiệu lực trong một khoảng thời gian ngắn.</p>
                <div style='text-align:center; margin:32px 0;'>
                    <a class='button' href='{safeResetUrl}'>Đặt lại mật khẩu</a>
                </div>
                <div class='info-box' style='border-left-color: #ffc107;'>
                    <p style='margin:0; color:#856404;'><strong>Lưu ý quan trọng</strong></p>
                    <p class='small' style='margin:12px 0 0 0; color: #856404;'>Nếu bạn không phải là người yêu cầu đặt lại mật khẩu, vui lòng bỏ qua email này. Tài khoản của bạn vẫn được an toàn. Đừng chia sẻ email này với bất kỳ ai.</p>
                </div>
                <p class='small' style='margin-top:24px; text-align:center; font-style:italic;'>Ví Nhỏ cam kết bảo vệ an toàn cho dữ liệu tài chính của bạn.</p>";

			return WrapHtml("Yêu cầu đặt lại mật khẩu cho tài khoản Ví Nhỏ", "Hướng dẫn đặt lại mật khẩu", body);
		}
	}
}
