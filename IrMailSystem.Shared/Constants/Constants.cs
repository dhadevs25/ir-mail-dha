

namespace IrMailSystem.Shared.Constants;

public static class CommonConstants
{
    public static class Common
    {
        public static class Statuses
        {
            public const string Inactive = "INACTIVE";
            public const string Active = "ACTIVE";
        }
    }

    public static class SmtpConfig
    {
        /// <summary>
        /// Các giao thức bảo mật hỗ trợ cho SMTP
        /// </summary>
        public static class SecurityProtocol
        {
            public const string None = "NONE";
            public const string Ssl = "SSL";
            public const string Tls = "TLS";
            public const string StartTls = "STARTTLS";
        }
    }

    public static class Variable
    {
        /// <summary>
        /// Các phạm vi của biến
        /// </summary>
        public static class Scope
        {
            public const string Global = "GLOBAL";
            public const string User = "USER";
        }
    }

    public static class RecipientConfig
    {   
        /// <summary>
        /// Kiểu cấu hình người nhận
        /// </summary>
        //public static class ConfigType
        //{
        //    /// <summary>
        //    /// Không có người nhận nào
        //    /// </summary>
        //    public const string None = "NONE";

        //    /// <summary>
        //    /// Tất cả người dùng
        //    /// </summary>
        //    public const string All = "ALL";

        //    /// <summary>
        //    /// Tất cả người dùng và những người dùng bị loại trừ
        //    /// </summary>
        //    public const string ExcludedUsers = "EXCLUDED_USERS";

        //    /// <summary>
        //    /// Chỉ những người dùng cụ thể
        //    /// </summary>
        //    public const string SpecificUsers = "SPECIFIC_USERS";

        //    /// <summary>
        //    /// Chỉ những nhóm người dùng cụ thể
        //    /// </summary>
        //    public const string SpecificGroups = "SPECIFIC_GROUPS";
        //}
    }
}
