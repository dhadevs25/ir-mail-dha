using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.RecipientConfigs;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using IrMailSystem.Shared.Entities.RecipientConfigs;
using IrMailSystem.Shared.Extensions;
using IrMailSystem.Shared.Exceptions;
using IrMailSystem.Shared.Services.RecipientConfigs.Helpers;
using IrMailSystem.Shared.Helpers;

namespace IrMailSystem.Shared.Services.RecipientConfigs
{
    /// <summary>
    /// Interface cho Column Mapping Service
    /// </summary>
    public interface IColumnMappingService
    {
        Task<BaseResponse<List<ColumnMappingConfigurationModel>>> GetAllMappingsAsync(int recipientConfigId);
        Task<BaseResponse<List<ColumnMappingConfigurationModel>>> GetAllMappingsAsync();
        Task<BaseResponse<ColumnMappingConfigurationModel?>> GetMappingByIdAsync(int mappingId);
        Task<BaseResponse<TPaging<ColumnMappingConfigurationModel>>> GetMappingsPagedAsync(int pageIndex, int pageSize, string? query = null);
        Task<BaseResponse<ColumnMappingConfigurationModel?>> GetDefaultMappingAsync(int recipientConfigId);
        Task<BaseResponse<int>> CreateMappingAsync(CreateColumnMappingRequestModel request, int? actorId = null);
        Task<BaseResponse<bool>> UpdateMappingAsync(int mappingId, CreateColumnMappingRequestModel request, int? actorId = null);
        Task<BaseResponse<bool>> DeleteMappingAsync(int mappingId, int? actorId = null);
        Task<BaseResponse<bool>> SetAsDefaultMappingAsync(int mappingId, int? actorId = null);
        Task<BaseResponse<AutoDetectMappingResponseModel>> AutoDetectMappingAsync(AutoDetectMappingRequestModel request);
        Task<BaseResponse<List<FieldInfoModel>>> GetAvailableFieldsAsync();
        ImportClientData ApplyMapping(Dictionary<string, string> rowData, List<ColumnMappingItemModel> mappings);
        List<ColumnMappingItemModel> GetDefaultMapping();
    }

    /// <summary>
    /// Service implementation cho Column Mapping
    /// </summary>
    public class ColumnMappingService : IColumnMappingService
    {
        private readonly ILogger<ColumnMappingService> _logger;

        // Header mappings dictionary - static readonly for performance
        private static readonly Dictionary<string, (string targetField, string dataType, bool isRequired)> HeaderMappings =
            new(StringComparer.OrdinalIgnoreCase)
            {
                // Email variations
                ["email"] = ("Email", "string", true),
                ["e-mail"] = ("Email", "string", true),
                ["mail"] = ("Email", "string", true),
                ["mail_address"] = ("Email", "string", true),

                // Name variations
                ["name"] = ("FullName", "string", false),
                ["fullname"] = ("FullName", "string", false),
                ["full_name"] = ("FullName", "string", false),
                ["ho_ten"] = ("FullName", "string", false),
                ["hoten"] = ("FullName", "string", false),

                ["firstname"] = ("FirstName", "string", false),
                ["first_name"] = ("FirstName", "string", false),
                ["ten"] = ("FirstName", "string", false),

                ["lastname"] = ("LastName", "string", false),
                ["last_name"] = ("LastName", "string", false),
                ["ho"] = ("LastName", "string", false),

                ["middlename"] = ("MiddleName", "string", false),
                ["middle_name"] = ("MiddleName", "string", false),
                ["tendem"] = ("MiddleName", "string", false),
                ["ten_dem"] = ("MiddleName", "string", false),

                // Phone variations
                ["phone"] = ("Phone", "string", false),
                ["phonenumber"] = ("PhoneNumber", "string", false),
                ["phone_number"] = ("PhoneNumber", "string", false),
                ["telephone"] = ("PhoneNumber", "string", false),
                ["mobile"] = ("PhoneNumber", "string", false),
                ["mobile_phone"] = ("PhoneNumber", "string", false),
                ["dienthoai"] = ("PhoneNumber", "string", false),
                ["sdt"] = ("PhoneNumber", "string", false),
                ["sodienthoai"] = ("PhoneNumber", "string", false),

                // Address variations
                ["address"] = ("Address", "string", false),
                ["address_line_1"] = ("Address", "string", false),
                ["office_address"] = ("Address", "string", false),
                ["diachi"] = ("Address", "string", false),
                ["dia_chi"] = ("Address", "string", false),

                // Birthday variations
                ["birthday"] = ("Birthday", "date", false),
                ["birth_date"] = ("Birthday", "date", false),
                ["birthdate"] = ("Birthday", "date", false),
                ["date_of_birth"] = ("Birthday", "date", false),
                ["dob"] = ("Birthday", "date", false),
                ["ngaysinh"] = ("Birthday", "date", false),
                ["ngay_sinh"] = ("Birthday", "date", false),

                // Username variations
                ["username"] = ("UserName", "string", false),
                ["user_name"] = ("UserName", "string", false),
                ["user_id"] = ("UserName", "string", false),
                ["login"] = ("UserName", "string", false),
                ["login_name"] = ("UserName", "string", false),
                ["account"] = ("UserName", "string", false),
                ["clientid"] = ("UserName", "string", false),
                ["client_id"] = ("UserName", "string", false),
                ["id"] = ("UserName", "string", false),
            };

        // Field sort order - static readonly for performance
        private static readonly Dictionary<string, int> FieldSortOrders = new()
        {
            ["Email"] = 1,
            ["UserName"] = 2,
            ["PhoneNumber"] = 3,
            ["Address"] = 4,
            ["FullName"] = 5,
            ["FirstName"] = 6,
            ["LastName"] = 7,
            ["MiddleName"] = 8,
            ["Birthday"] = 9,
            ["Phone"] = 10
        };

        private readonly IrMailSystemDbContext _dbContext;

        public ColumnMappingService(ILogger<ColumnMappingService> logger, IrMailSystemDbContext dbContext)
        {
            _logger = logger;
            _dbContext = dbContext;

            // Ensure DefaultMapping exists in DB and is set as default
            EnsureDefaultMappingExists().GetAwaiter().GetResult();
        }

        private async Task EnsureDefaultMappingExists()
        {
            // Check if DefaultMapping exists (by name or unique fields)
            var defaultConfig = await _dbContext.ColumnMappingConfigurations
                .Include(c => c.Mappings)
                .FirstOrDefaultAsync(c => c.ConfigName == "Default Mapping" && !c.IsDeleted);

            if (defaultConfig == null)
            {
                // Create new default config
                var entity = new Entities.RecipientConfigs.ColumnMappingConfigurationEntity
                {
                    ConfigName = "Default Mapping",
                    IsDefault = true,
                    CreatedAt = DateTime.UtcNow,
                };
                foreach (var m in DefaultMapping)
                {
                    var item = new ColumnMappingItemEntity
                    {
                        SourceColumnName = m.SourceColumnName,
                        TargetFieldName = m.TargetFieldName,
                        DataType = m.DataType,
                        DefaultValue = m.DefaultValue,
                        IsRequired = m.IsRequired,
                        ValidationRule = m.ValidationRule,
                        TransformRule = m.TransformRule,
                        SortOrder = m.SortOrder,
                        CreatedAt = DateTime.UtcNow
                    };
                    entity.Mappings.Add(item);
                }
                _dbContext.ColumnMappingConfigurations.Add(entity);
                await _dbContext.SaveChangesAsync();
            }
            else
            {
                // Ensure IsDefault is true
                if (!defaultConfig.IsDefault)
                {
                    defaultConfig.IsDefault = true;
                    defaultConfig.UpdatedAt = DateTime.UtcNow;
                    await _dbContext.SaveChangesAsync();
                }
            }
        }

        public async Task<BaseResponse<List<ColumnMappingConfigurationModel>>> GetAllMappingsAsync(int recipientConfigId)
        {
            // Read from DB
            var configs = await _dbContext.ColumnMappingConfigurations
                .Where(c => !c.IsDeleted && c.RecipientConfigs.Any(rc => rc.Id == recipientConfigId))
                .Include(c => c.Mappings.Where(m => !m.IsDeleted))
                .ToListAsync();

            var mapped = configs.Select(c => new ColumnMappingConfigurationModel
            {
                Id = c.Id,
                RecipientConfigId = recipientConfigId,
                ConfigName = c.ConfigName,
                IsDefault = c.IsDefault,
                CreatedAt = c.CreatedAt,
                CreatedBy = c.CreatedBy,
                UpdatedAt = c.UpdatedAt,
                UpdatedBy = c.UpdatedBy,
                Mappings = c.Mappings.OrderBy(m => m.SortOrder).Select(m => new ColumnMappingItemModel
                {
                    SourceColumnName = m.SourceColumnName,
                    TargetFieldName = m.TargetFieldName,
                    DataType = m.DataType,
                    DefaultValue = m.DefaultValue,
                    IsRequired = m.IsRequired,
                    ValidationRule = m.ValidationRule,
                    TransformRule = m.TransformRule,
                    SortOrder = m.SortOrder
                }).ToList()
            }).ToList();

            if (configs == null || configs.Count == 0)
            {
                var defaultMapping = CreateDefaultMappingConfiguration(recipientConfigId);
                return Helper.CreateSuccessResponse(new List<ColumnMappingConfigurationModel> { defaultMapping });
            }

            return Helper.CreateSuccessResponse(mapped);
        }

        public async Task<BaseResponse<ColumnMappingConfigurationModel?>> GetMappingByIdAsync(int mappingId)
        {
            var entity = await _dbContext.ColumnMappingConfigurations
                .Where(c => !c.IsDeleted)
                .Include(c => c.Mappings.Where(m => !m.IsDeleted))
                .FirstOrDefaultAsync(c => c.Id == mappingId);

            if (entity == null)
                throw new NotFoundException("Column mapping không tồn tại");

            var config = new ColumnMappingConfigurationModel
            {
                Id = entity.Id,
                RecipientConfigId = entity.RecipientConfigs.FirstOrDefault()?.Id ?? 0,
                ConfigName = entity.ConfigName,
                IsDefault = entity.IsDefault,
                CreatedAt = entity.CreatedAt,
                CreatedBy = entity.CreatedBy,
                UpdatedAt = entity.UpdatedAt,
                UpdatedBy = entity.UpdatedBy,
                Mappings = entity.Mappings.OrderBy(m => m.SortOrder).Select(m => new ColumnMappingItemModel
                {
                    SourceColumnName = m.SourceColumnName,
                    TargetFieldName = m.TargetFieldName,
                    DataType = m.DataType,
                    DefaultValue = m.DefaultValue,
                    IsRequired = m.IsRequired,
                    ValidationRule = m.ValidationRule,
                    TransformRule = m.TransformRule,
                    SortOrder = m.SortOrder
                }).ToList()
            };

            return Helper.CreateSuccessResponse<ColumnMappingConfigurationModel?>(config);
        }

        public async Task<BaseResponse<ColumnMappingConfigurationModel?>> GetDefaultMappingAsync(int recipientConfigId)
        {
            var entity = await _dbContext.ColumnMappingConfigurations
                .Where(c => !c.IsDeleted && c.RecipientConfigs.Any(rc => rc.Id == recipientConfigId))
                .Include(c => c.Mappings.Where(m => !m.IsDeleted))
                .FirstOrDefaultAsync(c => c.IsDefault);

            if (entity == null)
            {
                var defaultMapping = CreateDefaultMappingConfiguration(recipientConfigId);
                return Helper.CreateSuccessResponse<ColumnMappingConfigurationModel?>(defaultMapping);
            }

            var config = new ColumnMappingConfigurationModel
            {
                Id = entity.Id,
                RecipientConfigId = entity.RecipientConfigs.FirstOrDefault()?.Id ?? recipientConfigId,
                ConfigName = entity.ConfigName,
                IsDefault = entity.IsDefault,
                CreatedAt = entity.CreatedAt,
                CreatedBy = entity.CreatedBy,
                UpdatedAt = entity.UpdatedAt,
                UpdatedBy = entity.UpdatedBy,
                Mappings = entity.Mappings.OrderBy(m => m.SortOrder).Select(m => new ColumnMappingItemModel
                {
                    SourceColumnName = m.SourceColumnName,
                    TargetFieldName = m.TargetFieldName,
                    DataType = m.DataType,
                    DefaultValue = m.DefaultValue,
                    IsRequired = m.IsRequired,
                    ValidationRule = m.ValidationRule,
                    TransformRule = m.TransformRule,
                    SortOrder = m.SortOrder
                }).ToList()
            };

            return Helper.CreateSuccessResponse<ColumnMappingConfigurationModel?>(config);
        }

        public async Task<BaseResponse<List<ColumnMappingConfigurationModel>>> GetAllMappingsAsync()
        {
            var configs = await _dbContext.ColumnMappingConfigurations
                .Where(c => !c.IsDeleted)
                .Include(c => c.Mappings.Where(m => !m.IsDeleted))
                .ToListAsync();

            var mapped = configs.Select(c => new ColumnMappingConfigurationModel
            {
                Id = c.Id,
                RecipientConfigId = c.RecipientConfigs.FirstOrDefault()?.Id ?? 0,
                ConfigName = c.ConfigName,
                IsDefault = c.IsDefault,
                CreatedAt = c.CreatedAt,
                CreatedBy = c.CreatedBy,
                UpdatedAt = c.UpdatedAt,
                UpdatedBy = c.UpdatedBy,
                Mappings = c.Mappings.OrderBy(m => m.SortOrder).Select(m => new ColumnMappingItemModel
                {
                    SourceColumnName = m.SourceColumnName,
                    TargetFieldName = m.TargetFieldName,
                    DataType = m.DataType,
                    DefaultValue = m.DefaultValue,
                    IsRequired = m.IsRequired,
                    ValidationRule = m.ValidationRule,
                    TransformRule = m.TransformRule,
                    SortOrder = m.SortOrder
                }).ToList()
            }).ToList();

            return Helper.CreateSuccessResponse(mapped);
        }

        public async Task<BaseResponse<TPaging<ColumnMappingConfigurationModel>>> GetMappingsPagedAsync(int pageIndex, int pageSize, string? query = null)
        {
            if (pageIndex <= 0) pageIndex = 1;
            if (pageSize <= 0) pageSize = 10;

            var baseQuery = _dbContext.ColumnMappingConfigurations.Where(c => !c.IsDeleted).AsQueryable();

            if (!string.IsNullOrWhiteSpace(query))
            {
                baseQuery = baseQuery.Where(c => c.ConfigName.Contains(query));
            }

            var totalRecords = await baseQuery.CountAsync();

            var items = await baseQuery
                .OrderByDescending(c => c.CreatedAt)
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .Include(c => c.Mappings.Where(m => !m.IsDeleted))
                .ToListAsync();

            var models = items.Select(c => new ColumnMappingConfigurationModel
            {
                Id = c.Id,
                RecipientConfigId = c.RecipientConfigs.FirstOrDefault()?.Id ?? 0,
                ConfigName = c.ConfigName,
                IsDefault = c.IsDefault,
                CreatedAt = c.CreatedAt,
                CreatedBy = c.CreatedBy,
                UpdatedAt = c.UpdatedAt,
                UpdatedBy = c.UpdatedBy,
                Mappings = c.Mappings.OrderBy(m => m.SortOrder).Select(m => new ColumnMappingItemModel
                {
                    SourceColumnName = m.SourceColumnName,
                    TargetFieldName = m.TargetFieldName,
                    DataType = m.DataType,
                    DefaultValue = m.DefaultValue,
                    IsRequired = m.IsRequired,
                    ValidationRule = m.ValidationRule,
                    TransformRule = m.TransformRule,
                    SortOrder = m.SortOrder
                }).ToList()
            }).ToList();

            var paging = new TPaging<ColumnMappingConfigurationModel>
            {
                TotalRecords = totalRecords,
                Pages = (int)Math.Ceiling((double)totalRecords / pageSize),
                TotalRecordsPerPage = pageSize,
                PageIndex = pageIndex,
                PageSize = pageSize,
                Items = models
            };

            return Helper.CreateSuccessResponse(paging);
        }

        public async Task<BaseResponse<int>> CreateMappingAsync(CreateColumnMappingRequestModel request, int? actorId = null)
        {
            if (string.IsNullOrEmpty(request.ConfigName))
                throw new DomainValidationException("Tên cấu hình không được để trống");

            var entity = new Entities.RecipientConfigs.ColumnMappingConfigurationEntity
            {
                ConfigName = request.ConfigName,
                IsDefault = request.IsDefault,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = actorId
            };

            // Add mapping items
            foreach (var m in request.Mappings)
            {
                var item = new ColumnMappingItemEntity
                {
                    SourceColumnName = m.SourceColumnName,
                    TargetFieldName = m.TargetFieldName,
                    DataType = m.DataType,
                    DefaultValue = m.DefaultValue,
                    IsRequired = m.IsRequired,
                    ValidationRule = m.ValidationRule,
                    TransformRule = m.TransformRule,
                    SortOrder = m.SortOrder,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = actorId
                };
                entity.Mappings.Add(item);
            }

            // If a recipientConfigId is provided, create association
            if (request.RecipientConfigId > 0)
            {
                var rc = await _dbContext.RecipientConfigs.FindAsync(request.RecipientConfigId);
                if (rc != null)
                {
                    entity.RecipientConfigs.Add(rc);
                }
            }

            _dbContext.ColumnMappingConfigurations.Add(entity);
            await _dbContext.SaveChangesAsync();

            SharedSerilog.Information($"Created column mapping {entity.Id} for config {request.RecipientConfigId}");
            return Helper.CreateSuccessResponse(entity.Id, "Tạo column mapping thành công");
        }

        public async Task<BaseResponse<bool>> UpdateMappingAsync(int mappingId, CreateColumnMappingRequestModel request, int? actorId = null)
        {
            var existing = await _dbContext.ColumnMappingConfigurations
                .Include(c => c.Mappings)
                .Include(c => c.RecipientConfigs)
                .FirstOrDefaultAsync(c => c.Id == mappingId);

            if (existing == null)
                throw new NotFoundException("Column mapping không tồn tại");

            existing.ConfigName = request.ConfigName;
            existing.IsDefault = request.IsDefault;
            existing.UpdatedAt = DateTime.UtcNow;
            existing.UpdatedBy = actorId;

            // Replace mapping items: soft-delete existing items then add new ones
            foreach (var item in existing.Mappings)
            {
                item.IsDeleted = true;
                item.DeletedAt = DateTime.UtcNow;
                item.DeletedBy = actorId;
            }

            existing.Mappings.Clear();

            foreach (var m in request.Mappings)
            {
                var newItem = new ColumnMappingItemEntity
                {
                    SourceColumnName = m.SourceColumnName,
                    TargetFieldName = m.TargetFieldName,
                    DataType = m.DataType,
                    DefaultValue = m.DefaultValue,
                    IsRequired = m.IsRequired,
                    ValidationRule = m.ValidationRule,
                    TransformRule = m.TransformRule,
                    SortOrder = m.SortOrder,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = actorId
                };

                existing.Mappings.Add(newItem);
            }

            await _dbContext.SaveChangesAsync();
            SharedSerilog.Information($"Updated column mapping {mappingId}");
            return Helper.CreateSuccessResponse(true, "Cập nhật column mapping thành công");
        }

        public async Task<BaseResponse<bool>> DeleteMappingAsync(int mappingId, int? actorId = null)
        {
            var existing = await _dbContext.ColumnMappingConfigurations
                .Include(c => c.Mappings)
                .Include(c => c.RecipientConfigs)
                .FirstOrDefaultAsync(c => c.Id == mappingId);

            if (existing == null)
                throw new NotFoundException("Column mapping không tồn tại");

            // Prevent deletion of DefaultMapping
            if (existing.ConfigName == "Default Mapping")
                throw new DomainValidationException("Không thể xóa cấu hình mặc định!");

            existing.IsDeleted = true;
            existing.DeletedAt = DateTime.UtcNow;
            existing.DeletedBy = actorId;

            foreach (var item in existing.Mappings)
            {
                item.IsDeleted = true;
                item.DeletedAt = DateTime.UtcNow;
                item.DeletedBy = actorId;
            }

            await _dbContext.SaveChangesAsync();
            SharedSerilog.Information($"Deleted column mapping {mappingId}");
            return Helper.CreateSuccessResponse(true, "Xóa column mapping thành công");
        }

        public async Task<BaseResponse<bool>> SetAsDefaultMappingAsync(int mappingId, int? actorId = null)
        {
            var target = await _dbContext.ColumnMappingConfigurations.Include(c => c.RecipientConfigs).FirstOrDefaultAsync(c => c.Id == mappingId);
            if (target == null)
                throw new NotFoundException("Column mapping không tồn tại");

            // Unset other defaults for the same recipient config(s)
            var associatedRcIds = target.RecipientConfigs.Select(rc => rc.Id).ToList();
            var others = await _dbContext.ColumnMappingConfigurations
                .Where(c => c.RecipientConfigs.Any(rc => associatedRcIds.Contains(rc.Id)) && c.IsDefault && c.Id != mappingId)
                .ToListAsync();

            foreach (var o in others)
            {
                o.IsDefault = false;
                o.UpdatedAt = DateTime.UtcNow;
                o.UpdatedBy = actorId;
            }

            target.IsDefault = true;
            target.UpdatedAt = DateTime.UtcNow;
            target.UpdatedBy = actorId;

            await _dbContext.SaveChangesAsync();
            SharedSerilog.Information($"Set column mapping {mappingId} as default");
            return Helper.CreateSuccessResponse(true, "Đặt mapping làm mặc định thành công");
        }

        public async Task<BaseResponse<AutoDetectMappingResponseModel>> AutoDetectMappingAsync(AutoDetectMappingRequestModel request)
        {
            var suggestedMappings = new List<ColumnMappingItemModel>();
            var unmappedHeaders = new List<string>();
            var totalHeaders = request.FileHeaders.Count;
            var mappedCount = 0;

            foreach (var header in request.FileHeaders)
            {
                var suggestedMapping = SuggestMapping(header);
                if (suggestedMapping != null)
                {
                    suggestedMappings.Add(suggestedMapping);
                    mappedCount++;
                }
                else
                {
                    unmappedHeaders.Add(header);
                }
            }

            var confidenceScore = totalHeaders > 0 ? (double)mappedCount / totalHeaders : 0;
            await Task.CompletedTask;

            return Helper.CreateSuccessResponse(new AutoDetectMappingResponseModel
            {
                SuggestedMappings = suggestedMappings,
                UnmappedHeaders = unmappedHeaders,
                ConfidenceScore = confidenceScore
            });
        }

        public async Task<BaseResponse<List<FieldInfoModel>>> GetAvailableFieldsAsync()
        {
            var fields = ImportClientDataFieldsModel.GetAllFields();
            await Task.CompletedTask;
            return Helper.CreateSuccessResponse(fields);
        }

        public ImportClientData ApplyMapping(Dictionary<string, string> rowData, List<ColumnMappingItemModel> mappings)
        {
            var clientData = new ImportClientData();

            // Build a normalized lookup for rowData keys to handle case, spaces and diacritics
            var normalizedRowData = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kvp in rowData)
            {
                var key = ImportValidationHelper.NormalizeHeader(kvp.Key);
                if (!normalizedRowData.ContainsKey(key))
                    normalizedRowData[key] = kvp.Value;
            }

            foreach (var mapping in mappings)
            {
                var normalizedSource = ImportValidationHelper.NormalizeHeader(mapping.SourceColumnName ?? string.Empty);

                if (!normalizedRowData.TryGetValue(normalizedSource, out var rawValue))
                {
                    // Fallback: try original key lookup (case-insensitive)
                    rowData.TryGetValue(mapping.SourceColumnName ?? string.Empty, out rawValue);
                }

                if (string.IsNullOrWhiteSpace(rawValue))
                {
                    rawValue = mapping.DefaultValue;
                }

                if (string.IsNullOrWhiteSpace(rawValue))
                {
                    if (mapping.IsRequired)
                    {
                        SharedSerilog.Warning("Required field {FieldName} is missing value for column {ColumnName}",
                            mapping.TargetFieldName ?? "N/A", mapping.SourceColumnName ?? "N/A");
                    }
                    continue;
                }

                // Apply transformation if specified
                var transformedValue = ImportValidationHelper.ApplyTransformation(rawValue, mapping.TransformRule);

                // Apply validation if specified
                if (!string.IsNullOrEmpty(mapping.ValidationRule) && !ImportValidationHelper.ValidateValue(transformedValue, mapping.ValidationRule))
                {
                    SharedSerilog.Warning("Value {Value} failed validation for field {FieldName}",
                        transformedValue, mapping.TargetFieldName ?? "N/A");
                    continue;
                }

                // Map to target field
                MapValueToField(clientData, mapping.TargetFieldName ?? "N/A", transformedValue, mapping.DataType);
            }

            // Set raw data
            clientData.RawData = string.Join(",", rowData.Values);

            return clientData;
        }
        public List<ColumnMappingItemModel> GetDefaultMapping() => DefaultMapping;

        #region Private Methods
        private static readonly List<ColumnMappingItemModel> DefaultMapping = new()
        {
            new() { SourceColumnName = "Email", TargetFieldName = "Email", IsRequired = true, DataType = "string", SortOrder = 1 },
            new() { SourceColumnName = "UserName", TargetFieldName = "UserName", IsRequired = false, DataType = "string", SortOrder = 2 },
            new() { SourceColumnName = "PhoneNumber", TargetFieldName = "PhoneNumber", IsRequired = false, DataType = "string", SortOrder = 3 },
            new() { SourceColumnName = "Address", TargetFieldName = "Address", IsRequired = false, DataType = "string", SortOrder = 4 },
            new() { SourceColumnName = "FullName", TargetFieldName = "FullName", IsRequired = false, DataType = "string", SortOrder = 5 },
            new() { SourceColumnName = "FirstName", TargetFieldName = "FirstName", IsRequired = false, DataType = "string", SortOrder = 6 },
            new() { SourceColumnName = "LastName", TargetFieldName = "LastName", IsRequired = false, DataType = "string", SortOrder = 7 },
            new() { SourceColumnName = "MiddleName", TargetFieldName = "MiddleName", IsRequired = false, DataType = "string", SortOrder = 8 },
            new() { SourceColumnName = "Birthday", TargetFieldName = "Birthday", IsRequired = false, DataType = "date", SortOrder = 9 },
            new() { SourceColumnName = "Phone", TargetFieldName = "Phone", IsRequired = false, DataType = "string", SortOrder = 10 }
        };


        private ColumnMappingConfigurationModel CreateDefaultMappingConfiguration(int recipientConfigId)
        {
            return new ColumnMappingConfigurationModel
            {
                Id = 1,
                RecipientConfigId = recipientConfigId,
                ConfigName = "Default Mapping",
                Mappings = GetDefaultMapping(),
                IsDefault = true,
                CreatedAt = DateTime.UtcNow
            };
        }

        private ColumnMappingItemModel? SuggestMapping(string header)
        {
            var normalizedHeader = header.ToLower().Trim();

            if (HeaderMappings.TryGetValue(normalizedHeader, out var mapping))
            {
                return new ColumnMappingItemModel
                {
                    SourceColumnName = header,
                    TargetFieldName = mapping.targetField,
                    DataType = mapping.dataType,
                    IsRequired = mapping.isRequired,
                    SortOrder = GetFieldSortOrder(mapping.targetField)
                };
            }

            // Try partial matching
            foreach (var kvp in HeaderMappings)
            {
                if (normalizedHeader.Contains(kvp.Key) || kvp.Key.Contains(normalizedHeader))
                {
                    var partialMapping = kvp.Value;
                    return new ColumnMappingItemModel
                    {
                        SourceColumnName = header,
                        TargetFieldName = partialMapping.targetField,
                        DataType = partialMapping.dataType,
                        IsRequired = partialMapping.isRequired,
                        SortOrder = GetFieldSortOrder(partialMapping.targetField)
                    };
                }
            }

            return null;
        }

        private int GetFieldSortOrder(string fieldName) =>
            FieldSortOrders.TryGetValue(fieldName, out var order) ? order : 99;

        private void MapValueToField(ImportClientData clientData, string fieldName, string value, string? dataType)
        {
            try
            {
                switch (fieldName)
                {
                    case "Email":
                        clientData.Email = value;
                        break;
                    case "UserName":
                        clientData.UserName = value;
                        break;
                    case "PhoneNumber":
                        clientData.PhoneNumber = value;
                        break;
                    case "Address":
                        clientData.Address = value;
                        break;
                    case "FullName":
                        clientData.FullName = value;
                        break;
                    case "FirstName":
                        clientData.FirstName = value;
                        break;
                    case "LastName":
                        clientData.LastName = value;
                        break;
                    case "MiddleName":
                        clientData.MiddleName = value;
                        break;
                    case "Birthday":
                        if (dataType == "date" && DateTime.TryParse(value, out var birthday))
                        {
                            clientData.Birthday = ((DateTimeOffset)birthday).ToUnixTimeSeconds();
                        }
                        break;
                    case "Phone":
                        clientData.Phone = value;
                        break;
                    default:
                        SharedSerilog.Warning("Unknown field name: {FieldName}", fieldName);
                        break;
                }
            }
            catch (Exception ex)
            {
                SharedSerilog.Warning(ex, "Error mapping value {Value} to field {FieldName}", value, fieldName);
            }
        }

        #endregion
    }
}