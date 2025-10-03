namespace IrMailSystem.Shared.Constants
{
    public static class MessageCodes
    {

        public static class Common
        {
            public const string InternalError = "internal_error";
            public const string Unauthorized = "common.unauthorized";
            public const string Success = "common.success";
            public const string Failed = "common.failed";
            public const string Error = "common.error";
            public const string FileHandleError = "common.file_handle_error";
            public const string NotFound = "common.not_found";
            public const string InvalidRequest = "common.invalid_request";
            public const string CreateSuccess = "common.create.success";
            public const string CreateFailed = "common.create.failed";
            public const string UpdateSuccess = "common.update.success";
            public const string UpdateFailed = "common.update.failed";
            public const string DeleteSuccess = "common.delete.success";
            public const string DeleteFailed = "common.delete.failed";
            public const string GetSuccess = "common.get.success";

        }

        public static class Auth
        {
            public const string LoginSuccess = "auth.login.success";
            public const string LoginFailed = "auth.login.failed";
            public const string RegisterSuccess = "auth.register.success";
            public const string RegisterFailed = "auth.register.failed";
            public const string Unauthorized = "auth.unauthorized";
            public const string Forbidden = "auth.forbidden";
            public const string InvalidInput = "auth.invalid_input";
            public const string UserNameRequired = "auth.user_name_required";
            public const string EmailRequired = "auth.email_required";
            public const string PasswordRequired = "auth.password_required";
            public const string UserNameOrEmailExist = "auth.user_name_or_email_exist";
            public const string AccountNotFound = "auth.account_not_found";
            public const string PasswordNotCorrect = "auth.password_not_correct";
            public const string PasswordNotValid = "auth.password_not_valid";
            public const string AccountLockedContactAdmin = "auth.account_locked_contact_admin";
            public const string CannotChangeOwnPassword = "auth.cannot_change_own_password";
            public const string RoleNotFound = "auth.role_not_found";
            public const string CannotDeleteOwnAccount = "auth.cannot_delete_own_account";
            public const string InvalidGoogleToken = "auth.invalid_google_token";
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

        public static class Template
        {
            public const string TemplateNameIsNotMoreThan255Characters = "template.template_name_is_not_more_than_255_characters";
        }

        public static class Layout
        {
            public const string LayoutNameIsNotMoreThan255Characters = "layout.layout_name_is_not_more_than_255_characters";
        }

        public static class TemplateGroup
        {
            public const string TemplateGroupNameRequired = "template_group.name_required";
            public const string TemplateGroupNotFound = "template_group.not_found";
        }

        public static class CampaignCategory
        {
            public const string CampaignCategoryNameRequired = "campaign_category.name_required";
        }

        public static class Campaign
        {
            public const string CampaignNameRequired = "campaign.name_required";
            public const string CampaignNotFound = "campaign.not_found";
            public const string CampaignCategoryNotFound = "campaign.category_not_found";
        }

        public static class SmtpConfig
        {
            public const string ConnectSuccess = "smtp_config.connect.success";
            public const string ConnectFailed = "smtp_config.connect.failed";
        }

        public static class RecipientConfig
        {
            public const string ClientIdNotFound = "recipient_config.client_id_not_found";
            public const string GroupIdNotFound = "recipient_config.group_id_not_found";
            public const string IncludedConfigNotFound = "recipient_config.included_config_not_found";
            public const string ExcludedConfigNotFound = "recipient_config.excluded_config_not_found";
            public const string ConfigNameIsNotMoreThan255Characters = "recipient_config.config_name_is_not_more_than_255_characters";
        }

        public static class ImportedClientConfig
        {
            public const string FileRequired = "imported_client_config.file_required";
            public const string InvalidFileFormat = "imported_client_config.invalid_file_format";
            public const string FileProcessingError = "imported_client_config.file_processing_error";
            public const string EmptyFile = "imported_client_config.empty_file";
            public const string InvalidData = "imported_client_config.invalid_data";
            public const string DuplicateEmail = "imported_client_config.duplicate_email";
            public const string DatabaseError = "imported_client_config.database_error";
            public const string DatabaseConstraintError = "imported_client_config.database_constraint_error";
            public const string DuplicateDataError = "imported_client_config.duplicate_data_error";
            public const string TimeoutError = "imported_client_config.timeout_error";
        }

        public static class ImportedClient
        {
            public const string ConfigNotFound = "imported_client.config_not_found";
            public const string InvalidEmail = "imported_client.invalid_email";
            public const string EmailRequired = "imported_client.email_required";
            public const string DuplicateEmail = "imported_client.duplicate_email";
        }

        public static class Variable
        {
            public const string GlobalVarMustBeDifferentUserVar = "variable.global_var_must_be_different_user_var";
        }
    }
}
