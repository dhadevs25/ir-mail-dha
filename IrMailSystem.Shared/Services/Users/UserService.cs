using System.Net;
using System.Linq.Expressions;
using AutoMapper;
using IrMailSystem.Shared.Constants;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.Users;
using IrMailSystem.Shared.Repositories;
using IrMailSystem.Shared.Entities.Users;
using Microsoft.Extensions.Logging;
using IrMailSystem.Shared.Extensions;

namespace IrMailSystem.Shared.Services.Users
{
    public interface IUserService
    {
        Task<BaseResponse<TPaging<UserResponse>>> GetPagingPage(UserFilterModel model);
        Task<BaseResponse<UserResponse?>> GetProfileAsync(int userId);
        Task<BaseResponse<bool>> UpdateUserAsync(UserUpdate model);

    }

    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;
        private readonly ILogger<UserService> _logger;

        public UserService(IUserRepository userRepository, IMapper mapper, ILogger<UserService> logger)
        {
            _userRepository = userRepository;
            _mapper = mapper;
            _logger = logger;
        }

        /// <summary>
        /// Retrieves a paginated list of users based on the specified filter criteria.
        /// </summary>
        /// <param name="model">The filter model containing pagination parameters and search criteria.</param>
        /// <returns>A paginated response containing user data with filtering and pagination applied.</returns>
        /// <remarks>
        /// Supports filtering by Email, FullName, UserName, RoleId, Active status, and GlobalSearch.
        /// Handles null values safely and logs operations for monitoring.
        /// </remarks>
        public async Task<BaseResponse<TPaging<UserResponse>>> GetPagingPage(UserFilterModel model)
        {
            SharedSerilog.Information("Starting GetPagingPage with PageIndex: {PageIndex}, PageSize: {PageSize}",
                model.PageIndex, model.PageSize);

            try
            {
                var predicate = BuildUserFilterPredicate(model);

                var totalRecords = predicate != null ?
                    await _userRepository.CountAsync(predicate) :
                    await _userRepository.CountAsync();

                var users = await _userRepository.GetPagedAsync(model.PageIndex, model.PageSize, predicate);
                var userResponses = _mapper.Map<List<UserResponse>>(users);

                var totalPages = (int)Math.Ceiling((double)totalRecords / model.PageSize);
                var totalRecordsPerPage = users.Count;

                SharedSerilog.Information("GetPagingPage completed successfully. TotalRecords: {TotalRecords}, ReturnedRecords: {ReturnedRecords}",
                    totalRecords, totalRecordsPerPage);

                return new BaseResponse<TPaging<UserResponse>>
                {
                    Success = true,
                    Message = "Success",
                    MessageCode = MessageCodes.Common.Success,
                    Code = (int)HttpStatusCode.OK,
                    Data = new TPaging<UserResponse>
                    {
                        Items = userResponses,
                        TotalRecords = totalRecords,
                        Pages = totalPages,
                        TotalRecordsPerPage = totalRecordsPerPage,
                        PageIndex = model.PageIndex,
                        PageSize = model.PageSize
                    }
                };
            }
            catch (Exception ex)
            {
                SharedSerilog.Error(ex, "Error occurred in GetPagingPage with PageIndex: {PageIndex}, PageSize: {PageSize}",
                    model.PageIndex, model.PageSize);

                return new BaseResponse<TPaging<UserResponse>>
                {
                    Success = false,
                    Message = "An error occurred while retrieving users",
                    MessageCode = MessageCodes.Common.InternalError,
                    Code = (int)HttpStatusCode.InternalServerError,
                    Data = new TPaging<UserResponse>()
                };
            }
        }

        private static Expression<Func<User, bool>>? BuildUserFilterPredicate(UserFilterModel model)
        {
            if (IsFilterEmpty(model))
                return null;

            return u =>
                (string.IsNullOrWhiteSpace(model.Email) || u.Email.Contains(model.Email)) &&
                (string.IsNullOrWhiteSpace(model.FullName) || (u.FullName != null && u.FullName.Contains(model.FullName))) &&
                (string.IsNullOrWhiteSpace(model.UserName) || (u.UserName != null && u.UserName.Contains(model.UserName))) &&
                (!model.RoleId.HasValue || u.RoleId == model.RoleId) &&
                (!model.Active.HasValue || u.Active == model.Active) &&
                (string.IsNullOrWhiteSpace(model.GlobalSearch) ||
                 u.Email.Contains(model.GlobalSearch) ||
                 (u.FullName != null && u.FullName.Contains(model.GlobalSearch)) ||
                 (u.UserName != null && u.UserName.Contains(model.GlobalSearch)));
        }

        private static bool IsFilterEmpty(UserFilterModel model)
        {
            return string.IsNullOrWhiteSpace(model.Email) &&
                   string.IsNullOrWhiteSpace(model.FullName) &&
                   string.IsNullOrWhiteSpace(model.UserName) &&
                   !model.RoleId.HasValue &&
                   !model.Active.HasValue &&
                   string.IsNullOrWhiteSpace(model.GlobalSearch);
        }

        public async Task<BaseResponse<UserResponse?>> GetProfileAsync(int userId)
        {
            SharedSerilog.Information("Getting user profile for UserId: {UserId}", userId);

            try
            {
                var user = await _userRepository.GetByIdAsync(userId);
                if (user == null)
                {
                    SharedSerilog.Warning("User not found with UserId: {UserId}", userId);

                    return new BaseResponse<UserResponse?>
                    {
                        Success = false,
                        Message = "User not found",
                        MessageCode = MessageCodes.Common.NotFound,
                        Code = (int)HttpStatusCode.NotFound
                    };
                }

                var userResponse = _mapper.Map<UserResponse>(user);
                SharedSerilog.Information("Successfully retrieved profile for UserId: {UserId}", userId);

                return new BaseResponse<UserResponse?>
                {
                    Success = true,
                    Message = "Success",
                    MessageCode = MessageCodes.Common.Success,
                    Code = (int)HttpStatusCode.OK,
                    Data = userResponse
                };
            }
            catch (Exception ex)
            {
                SharedSerilog.Error(ex, "Error occurred while getting profile for UserId: {UserId}", userId);

                return new BaseResponse<UserResponse?>
                {
                    Success = false,
                    Message = "An error occurred while retrieving user profile",
                    MessageCode = MessageCodes.Common.InternalError,
                    Code = (int)HttpStatusCode.InternalServerError
                };
            }
        }

        public async Task<BaseResponse<bool>> UpdateUserAsync(UserUpdate model)
        {
            SharedSerilog.Information("Starting UpdateUser for UserId: {UserId}, ActorId: {ActorId}",
                model.Id!, model.ActorId!);

            // Validation
            var validationResult = ValidateUpdateUserRequest(model);
            if (!validationResult.Success)
            {
                SharedSerilog.Warning("UpdateUser validation failed: {Message}", validationResult.Message!);
                return validationResult;
            }

            try
            {
                // Tìm user
                var user = await _userRepository.GetByIdAsync(model.Id!.Value);
                if (user == null)
                {
                    SharedSerilog.Warning("User not found with UserId: {UserId}", model.Id);

                    return new BaseResponse<bool>
                    {
                        Success = false,
                        Message = $"User with Id {model.Id} not found",
                        MessageCode = MessageCodes.Common.NotFound,
                        Code = (int)HttpStatusCode.NotFound,
                        Data = false
                    };
                }

                var updatedFields = UpdateUserFields(user, model);

                if (updatedFields.Count == 0)
                {
                    SharedSerilog.Information("No changes detected for UserId: {UserId}", model.Id);

                    return new BaseResponse<bool>
                    {
                        Success = true,
                        Message = "No changes detected",
                        MessageCode = MessageCodes.Common.Success,
                        Code = (int)HttpStatusCode.OK,
                        Data = true
                    };
                }

                user.UpdatedBy = model.ActorId;
                user.UpdatedAt = DateTime.UtcNow;

                await _userRepository.UpdateAsync(user);
                await _userRepository.SaveChangesAsync();

                SharedSerilog.Information("Successfully updated user {UserId}. Updated fields: {UpdatedFields}",
                    model.Id, string.Join(", ", updatedFields));

                return new BaseResponse<bool>
                {
                    Success = true,
                    Message = "User updated successfully",
                    MessageCode = MessageCodes.Common.UpdateSuccess,
                    Code = (int)HttpStatusCode.OK,
                    Data = true
                };
            }
            catch (Exception ex)
            {
                SharedSerilog.Error(ex, "Error occurred while updating user {UserId}", model.Id!);

                return new BaseResponse<bool>
                {
                    Success = false,
                    Message = "Failed to update user",
                    MessageCode = MessageCodes.Common.InternalError,
                    Code = (int)HttpStatusCode.InternalServerError,
                    Data = false
                };
            }
        }

        private static BaseResponse<bool> ValidateUpdateUserRequest(UserUpdate model)
        {
            if (model.ActorId == null)
            {
                return new BaseResponse<bool>
                {
                    Success = false,
                    Message = "ActorId is required",
                    MessageCode = MessageCodes.Common.InvalidRequest,
                    Code = (int)HttpStatusCode.BadRequest,
                    Data = false
                };
            }

            if (model.Id == null)
            {
                return new BaseResponse<bool>
                {
                    Success = false,
                    Message = "Id is required",
                    MessageCode = MessageCodes.Common.InvalidRequest,
                    Code = (int)HttpStatusCode.BadRequest,
                    Data = false
                };
            }

            return new BaseResponse<bool> { Success = true };
        }

        private static List<string> UpdateUserFields(User user, UserUpdate model)
        {
            var updatedFields = new List<string>();

            if (!string.IsNullOrWhiteSpace(model.FullName) && user.FullName != model.FullName)
            {
                user.FullName = model.FullName;
                updatedFields.Add("FullName");
            }

            if (!string.IsNullOrWhiteSpace(model.Avatar) && user.Avatar != model.Avatar)
            {
                user.Avatar = model.Avatar;
                updatedFields.Add("Avatar");
            }

            return updatedFields;
        }

    }
}