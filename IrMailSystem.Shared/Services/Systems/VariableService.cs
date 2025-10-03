using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.Systems;
using IrMailSystem.Shared.Constants;
using IrMailSystem.Shared.Entities.Systems;
using Microsoft.Extensions.Logging;
using IrMailSystem.Shared.Extensions;
using System.Net;
using IrMailSystem.Shared.Repositories.Systems;

namespace IrMailSystem.Shared.Services.Systems;


public interface IVariableService
{
    Task<BaseResponse<int>> UpsertAsync(VariableModel model);
    Task<BaseResponse<bool>> DeleteAsync(int id, int actorId);
    Task<BaseResponse<VariableModel?>> GetByIdAsync(int id);
    Task<BaseResponse<TPaging<VariableModel>>> GetAllAsync();
    Task<BaseResponse<TPaging<VariableModel>>> GetPagingAsync(VariableFilterModel? filter);
    Task<BaseResponse<List<VariableModel>>> GetByScopeAsync(string scope);
}

public class VariableService : IVariableService
{
    private readonly IVariableRepository _variableRepo;
    private readonly ILogger<VariableService> _logger;

    public VariableService(IVariableRepository variableRepo, ILogger<VariableService> logger)
    {
        _variableRepo = variableRepo;
        _logger = logger;
    }

    public async Task<BaseResponse<int>> UpsertAsync(VariableModel model)
    {
        SharedSerilog.Information("Starting UpsertAsync for Variable: {VariableKey}", model.VariableKey!);

        try
        {
            // Validate unique key within scope
            var existingVariable = await _variableRepo.GetByVariableKeyAndScopeAsync(model.VariableKey, model.VariableScope);

            Variable variable;

            if (existingVariable != null && existingVariable.Id != model.Id)
            {
                return new BaseResponse<int>
                {
                    Success = false,
                    Message = $"Variable key '{model.VariableKey}' đã tồn tại trong scope '{model.VariableScope}'",
                    MessageCode = MessageCodes.Common.NotFound,
                    Code = (int)HttpStatusCode.Conflict,
                    Data = 0
                };
            }

            if (model.Id.HasValue && model.Id.Value > 0)
            {
                // Update existing variable
                var existingVar = await _variableRepo.GetByIdAsync(model.Id.Value);
                if (existingVar == null)
                {
                    return new BaseResponse<int>
                    {
                        Success = false,
                        Message = "Không tìm thấy variable để cập nhật",
                        MessageCode = MessageCodes.Common.NotFound,
                        Code = (int)HttpStatusCode.NotFound,
                        Data = 0
                    };
                }
                variable = existingVar;

                variable.VariableKey = model.VariableKey;
                variable.VariableName = model.VariableName;
                variable.VariableValue = model.VariableValue;
                variable.VariableScope = model.VariableScope;
                variable.UpdatedAt = DateTime.UtcNow;
                variable.UpdatedBy = model.ActorId;

                await _variableRepo.UpdateAsync(variable);
            }
            else
            {
                // Create new variable
                variable = new Variable
                {
                    VariableKey = model.VariableKey,
                    VariableName = model.VariableName,
                    VariableValue = model.VariableValue,
                    VariableScope = model.VariableScope,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = model.ActorId
                };

                await _variableRepo.AddAsync(variable);
            }
            await _variableRepo.SaveChangesAsync();

            return new BaseResponse<int>
            {
                Success = true,
                Message = model.Id.HasValue ? "Cập nhật variable thành công" : "Tạo variable thành công",
                MessageCode = model.Id.HasValue ? MessageCodes.Common.UpdateSuccess : MessageCodes.Common.CreateSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = variable.Id
            };
        }
        catch (Exception ex)
        {
            SharedSerilog.Error(ex, "Error occurred in UpsertAsync for Variable: {VariableKey}", model.VariableKey!);
            return new BaseResponse<int>
            {
                Success = false,
                Message = "Lỗi hệ thống khi xử lý variable",
                MessageCode = MessageCodes.Common.InternalError,
                Code = (int)HttpStatusCode.InternalServerError,
                Data = 0
            };
        }
    }

    public async Task<BaseResponse<bool>> DeleteAsync(int id, int actorId)
    {
        SharedSerilog.Information("Starting DeleteAsync for Variable id: {Id}", id);

        try
        {
            var variable = await _variableRepo.GetByIdAsync(id);
            if (variable == null)
            {
                return new BaseResponse<bool>
                {
                    Success = false,
                    Message = "Không tìm thấy variable để xóa",
                    MessageCode = MessageCodes.Common.NotFound,
                    Code = (int)HttpStatusCode.NotFound,
                    Data = false
                };
            }

            await _variableRepo.DeleteAsync(id, actorId);
            await _variableRepo.SaveChangesAsync();

            return new BaseResponse<bool>
            {
                Success = true,
                Message = "Xóa variable thành công",
                MessageCode = MessageCodes.Common.DeleteSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = true
            };
        }
        catch (Exception ex)
        {
            SharedSerilog.Error(ex, "Error occurred in DeleteAsync for Variable id: {Id}", id);
            return new BaseResponse<bool>
            {
                Success = false,
                Message = "Lỗi hệ thống khi xóa variable",
                MessageCode = MessageCodes.Common.InternalError,
                Code = (int)HttpStatusCode.InternalServerError,
                Data = false
            };
        }
    }

    public async Task<BaseResponse<VariableModel?>> GetByIdAsync(int id)
    {
        SharedSerilog.Information("Starting GetByIdAsync for Variable id: {Id}", id);

        try
        {
            var variable = await _variableRepo.GetByIdAsync(id);
            if (variable == null)
            {
                return new BaseResponse<VariableModel?>
                {
                    Success = false,
                    Message = "Không tìm thấy variable",
                    MessageCode = MessageCodes.Common.NotFound,
                    Code = (int)HttpStatusCode.NotFound,
                    Data = null
                };
            }

            var model = MapToModel(variable);

            return new BaseResponse<VariableModel?>
            {
                Success = true,
                Message = "Lấy thông tin variable thành công",
                MessageCode = MessageCodes.Common.GetSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = model
            };
        }
        catch (Exception ex)
        {
            SharedSerilog.Error(ex, "Error occurred in GetByIdAsync for Variable id: {Id}", id);
            return new BaseResponse<VariableModel?>
            {
                Success = false,
                Message = "Lỗi hệ thống khi lấy thông tin variable",
                MessageCode = MessageCodes.Common.InternalError,
                Code = (int)HttpStatusCode.InternalServerError,
                Data = null
            };
        }
    }

    public async Task<BaseResponse<TPaging<VariableModel>>> GetAllAsync()
    {
        var variables = await _variableRepo.GetAllAsync();
        var models = variables.Select(MapToModel).ToList();
        var totalItems = models.Count();

        var result = new TPaging<VariableModel>
        {
            Items = models,
            TotalRecords = totalItems,
            Pages = 1,
            TotalRecordsPerPage = totalItems,
            PageIndex = 1,
            PageSize = totalItems
        };

        return new BaseResponse<TPaging<VariableModel>>
        {
            Success = true,
            Message = "Lấy danh sách variables thành công",
            MessageCode = MessageCodes.Common.GetSuccess,
            Code = (int)HttpStatusCode.OK,
            Data = result
        };
    }
    public async Task<BaseResponse<TPaging<VariableModel>>> GetPagingAsync(VariableFilterModel? filter)
    {
        SharedSerilog.Information("Starting GetAllAsync for Variables with filter");

        try
        {
            // Set default filter if null
            filter ??= new VariableFilterModel();

            // Set default pagination if not provided
            if (filter.PageIndex <= 0) filter.PageIndex = 1;
            if (filter.PageSize <= 0) filter.PageSize = 10;

            var allVariables = await _variableRepo.GetAllAsync();
            var variables = allVariables.AsQueryable();

            // Apply filters only if they have values
            if (!string.IsNullOrEmpty(filter.VariableKey))
            {
                variables = variables.Where(v => v.VariableKey.Contains(filter.VariableKey, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrEmpty(filter.VariableName))
            {
                variables = variables.Where(v => v.VariableName.Contains(filter.VariableName, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrEmpty(filter.VariableScope))
            {
                variables = variables.Where(v => v.VariableScope == filter.VariableScope);
            }

            var totalItems = variables.Count();
            var pagedVariables = variables
                .Skip((filter.PageIndex - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToList();

            var models = pagedVariables.Select(MapToModel).ToList();

            var result = new TPaging<VariableModel>
            {
                Items = models,
                TotalRecords = totalItems,
                Pages = (int)Math.Ceiling((double)totalItems / filter.PageSize),
                TotalRecordsPerPage = filter.PageSize,
                PageIndex = filter.PageIndex,
                PageSize = filter.PageSize
            };

            return new BaseResponse<TPaging<VariableModel>>
            {
                Success = true,
                Message = "Lấy danh sách variables thành công",
                MessageCode = MessageCodes.Common.GetSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = result
            };
        }
        catch (Exception ex)
        {
            SharedSerilog.Error(ex, "Error occurred in GetAllAsync for Variables");

            // Safe fallback for error case
            var errorFilter = filter ?? new VariableFilterModel { PageIndex = 1, PageSize = 10 };

            return new BaseResponse<TPaging<VariableModel>>
            {
                Success = false,
                Message = "Lỗi hệ thống khi lấy danh sách variables",
                MessageCode = MessageCodes.Common.InternalError,
                Code = (int)HttpStatusCode.InternalServerError,
                Data = new TPaging<VariableModel>
                {
                    Items = new List<VariableModel>(),
                    TotalRecords = 0,
                    Pages = 0,
                    TotalRecordsPerPage = errorFilter.PageSize,
                    PageIndex = errorFilter.PageIndex,
                    PageSize = errorFilter.PageSize
                }
            };
        }
    }

    public async Task<BaseResponse<List<VariableModel>>> GetByScopeAsync(string scope)
    {
        SharedSerilog.Information("Starting GetByScopeAsync for scope: {Scope}", scope!);

        try
        {
            var variables = await _variableRepo.GetByVariableScopeAsync(scope);
            var models = variables.Select(MapToModel).ToList();

            return new BaseResponse<List<VariableModel>>
            {
                Success = true,
                Message = "Lấy danh sách variables theo scope thành công",
                MessageCode = MessageCodes.Common.GetSuccess,
                Code = (int)HttpStatusCode.OK,
                Data = models
            };
        }
        catch (Exception ex)
        {
            SharedSerilog.Error(ex, "Error occurred in GetByScopeAsync for scope: {Scope}", scope!);
            return new BaseResponse<List<VariableModel>>
            {
                Success = false,
                Message = "Lỗi hệ thống khi lấy danh sách variables theo scope",
                MessageCode = MessageCodes.Common.InternalError,
                Code = (int)HttpStatusCode.InternalServerError,
                Data = new List<VariableModel>()
            };
        }
    }

    private VariableModel MapToModel(Variable variable)
    {
        return new VariableModel
        {
            Id = variable.Id,
            VariableKey = variable.VariableKey,
            VariableName = variable.VariableName,
            VariableValue = variable.VariableValue,
            VariableScope = variable.VariableScope,
            CreatedAt = variable.CreatedAt,
            UpdatedAt = variable.UpdatedAt
        };
    }
}
