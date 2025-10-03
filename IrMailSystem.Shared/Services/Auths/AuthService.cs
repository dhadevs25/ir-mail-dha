using IrMailSystem.Shared.Models.Auth;
using IrMailSystem.Shared.Entities.Users;
using IrMailSystem.Shared.Constants;
using Microsoft.Extensions.Configuration;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Constants.Roles;
using Microsoft.Extensions.Logging;
using IrMailSystem.Shared.Helpers;
using IrMailSystem.Shared.Exceptions;
using Google.Apis.Auth;
using System.Net;
using IrMailSystem.Shared.Repositories;
using IrMailSystem.Shared.Services.Tokens;
using IrMailSystem.Shared.Services.Database;

namespace IrMailSystem.Shared.Services.Auths;

public class AuthService : IAuthService
{
    private const int MaxLoginAttempts = 5;
    private const int MinPasswordLength = 6;
    private const int MaxPasswordLength = 50;
    private const string PasswordPattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[!@#$%^&*()_+])(?!.*\s).+$";
    private const string EmailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";

    private readonly IUserRepository _userRepository;
    private readonly IRoleRepository _roleRepository;
    private readonly IConfiguration _config;
    private readonly ILogger<AuthService> _logger;
    private readonly IJwtService _jwtService;

    public AuthService(IConfiguration config, ILogger<AuthService> logger, IUserRepository userRepository, IRoleRepository roleRepository, IJwtService jwtService, IDatabaseSeederService databaseSeederService)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _roleRepository = roleRepository ?? throw new ArgumentNullException(nameof(roleRepository));
        _jwtService = jwtService ?? throw new ArgumentNullException(nameof(jwtService));
    }

    #region Public Methods - Authentication

    public async Task<BaseResponse<LoginResponse?>> LoginGoogleAsync(LoginGoogleRequest request)
    {
        // Validate Google JWT token với Client ID (optional - tăng bảo mật)
        var googleClientId = _config["Google:ClientId"];
        GoogleJsonWebSignature.Payload payload;

        if (!string.IsNullOrEmpty(googleClientId))
        {
            var settings = new GoogleJsonWebSignature.ValidationSettings()
            {
                Audience = new[] { googleClientId }
            };
            payload = await GoogleJsonWebSignature.ValidateAsync(request.Credential, settings);
        }
        else
        {
            payload = await GoogleJsonWebSignature.ValidateAsync(request.Credential);
        }

        var email = payload.Email.ToLower().Trim();
        var name = payload.Name;
        var picture = payload.Picture;

        var user = await _userRepository.GetByEmailAsync(email);

        if (user == null)
        {
            // Nếu chưa có user, tạo mới
            var noneRole = await _roleRepository.GetFirstOrDefaultAsync(r => r.RoleCode == Roles.None);
            user = new User
            {
                Email = email,
                UserName = email,
                FullName = name,
                Avatar = picture,
                Active = true,
                RoleId = noneRole?.Id,
                CreatedAt = DateTime.UtcNow,
                LoginLastedAt = DateTime.UtcNow,
                ActiveLastedAt = DateTime.UtcNow
            };

            await _userRepository.AddAsync(user);
            await _userRepository.SaveChangesAsync();
        }
        else
        {
            if (!user.Active || user.IsDeleted)
            {
                _logger.LogWarning("Attempt to login with locked or deleted account: {Email}", email);
                throw new UnauthorizedException("Tài khoản đã bị khóa hoặc không tồn tại, hãy liên hệ quản trị viên để được hỗ trợ");
            }

            user.LoginLastedAt = DateTime.UtcNow;
            user.ActiveLastedAt = DateTime.UtcNow;
            user.CountLoginTracking = 0;

            if (!string.IsNullOrEmpty(picture))
            {
                user.Avatar = picture;
            }

            await _userRepository.UpdateAsync(user);
            await _userRepository.SaveChangesAsync();
        }

        var role = await _roleRepository.GetFirstOrDefaultAsync(r => r.Id == user.RoleId);
        var token = _jwtService.GenerateToken(user);

        var response = new LoginResponse
        {
            AccessToken = token,
            Email = user.Email,
            UserName = user.UserName,
            FullName = user.FullName,
            RoleName = role?.RoleName,
            RoleCode = role?.RoleCode
        };

        return new BaseResponse<LoginResponse?>
        {
            Success = true,
            Data = response,
            Message = "Đăng nhập Google thành công",
            MessageCode = MessageCodes.Auth.LoginSuccess,
            Code = (int)HttpStatusCode.OK
        };
    }

    public async Task<BaseResponse<LoginResponse?>> LoginAsync(LoginModel model)
    {
        var user = await _userRepository.GetByEmailAsync(model.Email);

        if (!IsValidUserForLogin(user))
        {
            _logger.LogWarning("Login attempt for non-existing user: {Email}", model.Email);
            throw new NotFoundException("Tài khoản không tồn tại");
        }

        if (!user!.Active)
        {
            _logger.LogWarning("Login attempt for locked user: {Email}", model.Email);
            throw new UnauthorizedException("Tài khoản đã bị khóa, hãy liên hệ quản trị viên để được hỗ trợ");
        }

        if (!IsPasswordValid(model.Password, user.Password!))
        {
            await HandleInvalidPasswordAttempt(user);
            throw new DomainValidationException("Thông tin đăng nhập không chính xác");
        }

        var response = await CreateLoginResponse(user);
        return new BaseResponse<LoginResponse?>
        {
            Success = true,
            Data = response,
            Message = Messages.Auth.LoginSuccess
        };
    }

    public async Task<BaseResponse<bool>> RegisterAsync(RegisterModel model)
    {
        var validationResult = ValidateRegistrationInput(model);
        if (!validationResult.IsValid)
            throw new BadRequestException(validationResult.ErrorMessage);

        if (await IsUserAlreadyExists(model))
            throw new ConflictException("UserName hoặc Email đã tồn tại");

        await CreateAndSaveNewUser(model);

        return new BaseResponse<bool>
        {
            Success = true,
            Data = true,
            Message = "Đăng ký thành công",
            MessageCode = MessageCodes.Auth.RegisterSuccess,
        };
    }

    #endregion

    #region Public Methods - User Management

    public async Task<BaseResponse<bool>> ChangePasswordAsync(ChangePasswordModel model)
    {
        // Validate input data
        if (string.IsNullOrWhiteSpace(model.CurrentPassword))
            throw new BadRequestException("Mật khẩu hiện tại là bắt buộc");

        if (string.IsNullOrWhiteSpace(model.NewPassword))
            throw new BadRequestException("Mật khẩu mới là bắt buộc");

        // Validate new password
        var passwordValidation = ValidatePassword(model.NewPassword);
        if (!passwordValidation.IsValid)
            throw new DomainValidationException(passwordValidation.ErrorMessage);

        // Check if new password is same as current password
        if (model.CurrentPassword == model.NewPassword)
            throw new DomainValidationException("Mật khẩu mới phải khác mật khẩu hiện tại");

        if (!model.ActorId.HasValue)
            throw new BadRequestException("Actor ID không hợp lệ");

        var user = await _userRepository.GetByIdAsync(model.ActorId.Value);
        if (user == null || user.IsDeleted)
            throw new NotFoundException("User không tồn tại");

        if (!user.Active)
            throw new UnauthorizedException("Tài khoản đã bị khóa, hãy liên hệ quản trị viên để được hỗ trợ");

        if (!Helper.VerifyPassword(model.CurrentPassword, user.Password!))
            throw new DomainValidationException("Mật khẩu hiện tại không đúng");

        user.Password = Helper.HashPassword(model.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedBy = model.ActorId;
        user.RequestChangePassword = false;
        await _userRepository.UpdateAsync(user);
        await _userRepository.SaveChangesAsync();
        return new BaseResponse<bool>
        {
            Success = true,
            Data = true,
            Message = "Đổi mật khẩu thành công",
            MessageCode = MessageCodes.Common.UpdateSuccess,
        };
    }

    #endregion

    #region Public Methods - Admin Operations

    public async Task<BaseResponse<bool>> AdminChangePasswordAsync(AdminChangePasswordModel model)
    {
        var user = await _userRepository.GetByIdAsync(model.UserId);
        if (user == null || user.IsDeleted)
            throw new NotFoundException("User không tồn tại");

        if (model.UserId == model.ActorId)
            throw new DomainValidationException("Bạn không thể đổi mật khẩu cho chính mình");

        user.Password = Helper.HashPassword(model.Password);
        user.Active = true;
        user.CountLoginTracking = 0;
        user.BlockLoginAt = null;
        user.RequestChangePassword = true;
        await _userRepository.UpdateAsync(user);
        await _userRepository.SaveChangesAsync();
        return new BaseResponse<bool>
        {
            Success = true,
            Data = true,
            Message = "Đổi mật khẩu thành công",
            MessageCode = MessageCodes.Common.UpdateSuccess,
            Code = (int)HttpStatusCode.OK
        };
    }

    public async Task<BaseResponse<bool>> AdminUnlockUserAsync(int userId, int actorId)
    {
        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null || user.IsDeleted)
            throw new NotFoundException("User không tồn tại");

        user.Active = true;
        user.CountLoginTracking = 0;
        user.BlockLoginAt = null;
        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedBy = actorId;
        await _userRepository.UpdateAsync(user);
        await _userRepository.SaveChangesAsync();

        return new BaseResponse<bool>
        {
            Success = true,
            Data = true,
            Message = "Đã mở khóa tài khoản thành công",
            MessageCode = MessageCodes.Common.UpdateSuccess,
        };
    }

    public async Task<BaseResponse<bool>> AssignRoleAsync(AssignRoleModel model)
    {
        var user = await _userRepository.GetByIdAsync(model.UserId);
        if (user == null || user.IsDeleted)
            throw new NotFoundException(MessageCodes.Auth.AccountNotFound);

        var role = await _roleRepository.GetByIdAsync(model.RoleId);
        if (role == null)
            throw new NotFoundException(MessageCodes.Auth.RoleNotFound);

        user.RoleId = model.RoleId;
        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedBy = model.ActorId;
        await _userRepository.UpdateAsync(user);
        await _userRepository.SaveChangesAsync();
        return new BaseResponse<bool>
        {
            Success = true,
            Data = true,
            Message = "Gán quyền thành công",
            MessageCode = MessageCodes.Common.UpdateSuccess,
            Code = (int)HttpStatusCode.OK
        };
    }

    public async Task<BaseResponse<bool>> DeleteUserAsync(int userId, int actorId)
    {
        if (userId == actorId)
            throw new DomainValidationException("Bạn không thể xóa chính mình");

        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null || user.IsDeleted)
            throw new NotFoundException("User không tồn tại");

        user.IsDeleted = true;
        user.DeletedAt = DateTime.UtcNow;
        user.DeletedBy = actorId;
        await _userRepository.UpdateAsync(user);
        await _userRepository.SaveChangesAsync();
        return new BaseResponse<bool>
        {
            Success = true,
            Data = true,
            Message = "Xóa user thành công",
            MessageCode = MessageCodes.Common.DeleteSuccess,
            Code = (int)HttpStatusCode.OK
        };
    }

    #endregion

    #region Private Helper Methods - Validation

    private static (bool IsValid, string ErrorMessage) ValidatePassword(string password)
    {
        if (string.IsNullOrEmpty(password))
            return (false, "Mật khẩu là bắt buộc");

        if (password.Length < MinPasswordLength || password.Length > MaxPasswordLength)
            return (false, $"Mật khẩu phải có độ dài từ {MinPasswordLength} đến {MaxPasswordLength} ký tự");

        if (!HasRequiredPasswordComplexity(password))
            return (false, "Mật khẩu phải chứa ít nhất một chữ cái viết hoa, một chữ cái viết thường, một chữ số và một ký tự đặc biệt (!@#$%^&*()_+)");

        if (password.Contains(' '))
            return (false, "Mật khẩu không được chứa khoảng trắng");

        return (true, string.Empty);
    }

    private static bool HasRequiredPasswordComplexity(string password)
    {
        return System.Text.RegularExpressions.Regex.IsMatch(password, PasswordPattern);
    }


    private static bool IsValidUserForLogin(User? user) => user != null;

    private static bool IsPasswordValid(string inputPassword, string storedPassword)
    {
        // Use VerifyPassword to handle salted PBKDF2 hashes
        return Helper.VerifyPassword(inputPassword, storedPassword);
    }

    private static (bool IsValid, string ErrorMessage) ValidateRegistrationInput(RegisterModel model)
    {
        if (string.IsNullOrWhiteSpace(model.UserName))
            return (false, "Tên đăng nhập là bắt buộc");

        if (string.IsNullOrWhiteSpace(model.Email))
            return (false, "Email là bắt buộc");

        if (!System.Text.RegularExpressions.Regex.IsMatch(model.Email, EmailPattern))
            return (false, "Định dạng email không hợp lệ");

        var passwordValidation = ValidatePassword(model.Password);
        if (!passwordValidation.IsValid)
            return (false, passwordValidation.ErrorMessage);

        return (true, string.Empty);
    }

    #endregion

    #region Private Helper Methods - Login Operations

    private async Task HandleInvalidPasswordAttempt(User user)
    {
        user.CountLoginTracking++;
        if (user.CountLoginTracking >= MaxLoginAttempts)
        {
            user.Active = false;
            user.BlockLoginAt = DateTime.UtcNow;
        }
        await _userRepository.UpdateAsync(user);
        await _userRepository.SaveChangesAsync();
    }

    private async Task<LoginResponse> CreateLoginResponse(User user)
    {
        var role = await _roleRepository.GetFirstOrDefaultAsync(r => r.Id == user.RoleId);
        var token = _jwtService.GenerateToken(user);

        return new LoginResponse
        {
            AccessToken = token,
            Email = user.Email,
            UserName = user.UserName,
            FullName = user.FullName,
            RoleName = role?.RoleName,
            RoleCode = role?.RoleCode
        };
    }

    private static BaseResponse<LoginResponse?> CreateLoginFailureResponse(string message, string messageCode)
    {
        return new BaseResponse<LoginResponse?>
        {
            Success = false,
            Message = message,
            MessageCode = messageCode,
        };
    }

    #endregion

    #region Private Helper Methods - Registration Operations

    private async Task<bool> IsUserAlreadyExists(RegisterModel model)
    {
        var usernameExists = await _userRepository.IsUserNameExistsAsync(model.UserName);
        var emailExists = await _userRepository.IsEmailExistsAsync(model.Email);
        return usernameExists || emailExists;
    }

    private async Task CreateAndSaveNewUser(RegisterModel model)
    {
        var role = await _roleRepository.GetFirstOrDefaultAsync(r => r.RoleCode == Roles.None);
        var user = new User
        {
            UserName = model.UserName,
            Email = model.Email.ToLower().Trim(),
            Password = Helper.HashPassword(model.Password),
            RoleId = role?.Id,
            Active = true,
            CreatedAt = DateTime.UtcNow
        };

        await _userRepository.AddAsync(user);
        await _userRepository.SaveChangesAsync();
    }

    private static BaseResponse<bool> CreateRegisterFailureResponse(
        string message,
        string messageCode = MessageCodes.Common.InternalError)
    {
        return new BaseResponse<bool>
        {
            Success = false,
            Message = message,
            MessageCode = messageCode,
            Code = (int)HttpStatusCode.BadRequest
        };
    }

    #endregion
}
