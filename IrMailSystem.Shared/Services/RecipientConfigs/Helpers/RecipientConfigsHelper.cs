using System.Globalization;
using System.Text;
using IrMailSystem.Shared.Models.RecipientConfigs;

namespace IrMailSystem.Shared.Services.RecipientConfigs.Helpers
{
    internal static class ImportValidationHelper
    {
        public static bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }

        public static List<ExportClientData> CreateTemplateData()
        {
            return new List<ExportClientData>
            {
                new ExportClientData
                {
                    Email = "example@email.com",
                    UserName = "username_example",
                    PhoneNumber = "0123456789",
                    Address = "Địa chỉ mẫu",
                    FullName = "Họ và tên đầy đủ",
                    FirstName = "Tên",
                    LastName = "Họ",
                    MiddleName = "Tên đệm",
                    Birthday = new DateTime(1990, 1, 1),
                    Phone = "0987654321",
                    CreatedAt = DateTime.Now
                }
            };
        }

        public static string BuildImportInstructions()
        {
            var instructions = new StringBuilder();
            instructions.AppendLine("HƯỚNG DẪN IMPORT CLIENT:");
            instructions.AppendLine("1. Tải template file về máy");
            instructions.AppendLine("2. Điền thông tin client vào các cột tương ứng:");
            instructions.AppendLine("   - Email: Bắt buộc, phải đúng định dạng email");
            instructions.AppendLine("   - UserName: Tùy chọn, tên đăng nhập");
            instructions.AppendLine("   - PhoneNumber: Tùy chọn, số điện thoại");
            instructions.AppendLine("   - Address: Tùy chọn, địa chỉ");
            instructions.AppendLine("   - FullName: Tùy chọn, họ và tên đầy đủ");
            instructions.AppendLine("   - FirstName: Tùy chọn, tên");
            instructions.AppendLine("   - LastName: Tùy chọn, họ");
            instructions.AppendLine("   - MiddleName: Tùy chọn, tên đệm");
            instructions.AppendLine("   - Birthday: Tùy chọn, ngày sinh (dd/mm/yyyy)");
            instructions.AppendLine("   - Phone: Tùy chọn, số điện thoại phụ");
            instructions.AppendLine("3. Lưu file và upload lên hệ thống");
            instructions.AppendLine("4. Hệ thống sẽ kiểm tra và báo lỗi nếu có");
            instructions.AppendLine("");
            instructions.AppendLine("LưU Ý:");
            instructions.AppendLine("- Email không được trùng lặp trong cùng một cấu hình");
            instructions.AppendLine("- Hỗ trợ file CSV và Excel (.xlsx)");
            instructions.AppendLine("- Tối đa 10,000 bản ghi mỗi lần import");

            return instructions.ToString();
        }

        public static string NormalizeHeader(string header)
        {
            if (string.IsNullOrWhiteSpace(header))
                return string.Empty;

            var normalized = header.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (var ch in normalized)
            {
                var uc = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (uc != UnicodeCategory.NonSpacingMark)
                    sb.Append(ch);
            }

            var result = sb.ToString().Normalize(NormalizationForm.FormC);
            result = result.Replace(" ", "").Replace("_", "").ToLowerInvariant();
            return result;
        }

        public static string ApplyTransformation(string value, string? transformRule)
        {
            if (string.IsNullOrEmpty(transformRule) || string.IsNullOrEmpty(value))
                return value;

            try
            {
                return transformRule.ToLower() switch
                {
                    "trim" => value.Trim(),
                    "upper" => value.ToUpper(),
                    "lower" => value.ToLower(),
                    "title" => CultureInfo.CurrentCulture.TextInfo.ToTitleCase(value.ToLower()),
                    _ => value
                };
            }
            catch
            {
                return value;
            }
        }

        public static bool ValidateValue(string value, string validationRule)
        {
            if (string.IsNullOrEmpty(validationRule))
                return true;

            // Basic validation rules: email, notempty, numeric, date
            switch (validationRule.ToLower())
            {
                case "email":
                    return IsValidEmail(value);
                case "notempty":
                    return !string.IsNullOrWhiteSpace(value);
                case "numeric":
                    return double.TryParse(value, out _);
                case "date":
                    return DateTime.TryParse(value, out _);
                default:
                    return true;
            }
        }


    }
}
