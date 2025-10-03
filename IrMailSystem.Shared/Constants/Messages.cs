namespace IrMailSystem.Shared.Constants
{
    public static class Messages
    {
        public static class Auth
        {
            public const string LoginSuccess = "auth.login.success";
            public const string LoginFailed = "auth.login.failed";
            public const string Unauthorized = "auth.unauthorized";
            public const string InvalidInput = "auth.invalid_input";
        }

        public static class Campaign
        {
            public const string CreateSuccess = "campaign.create.success";
            public const string UpdateSuccess = "campaign.update.success";
            public const string NotFound = "campaign.not_found";
            public const string Invalid = "campaign.invalid";
        }

        public static class Common
        {
            public const string Success = "common.success";
            public const string Error = "common.error";
            public const string NotFound = "common.not_found";
            public const string InvalidRequest = "common.invalid_request";
            public const string CreateSuccess = "common.create.success";
            public const string UpdateSuccess = "common.update.success";
            public const string DeleteSuccess = "common.delete.success";
        }

        public static class File
        {
            public const string UploadSuccess = "file.upload.success";
            public const string UploadFailed = "file.upload.failed";
            public const string NotFound = "file.not_found";
        }

        public static class Validation
        {
            public const string Required = "validation.required";
            public const string InvalidFormat = "validation.invalid_format";
        }

        // Thêm các nhóm khác nếu cần
    }
}
