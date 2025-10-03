using IrMailSystem.Shared.Services.FileAttachments;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Models.FileAttachments;
using IrMailSystem.Shared.Constants;
using Microsoft.Extensions.Logging;
using System.Net;
using IrMailSystem.Shared.Extensions;
using IrMailSystem.Shared.Exceptions;
using IrMailSystem.Shared.Helpers;

namespace IrMailSystem.Shared.Services.FileAttachments;


public interface IFileAttachmentService
{
    Task<BaseResponse<int>> UpsertAsync(FileAttachmentModel model);
    Task<BaseResponse<bool>> DeleteAsync(int id, int actorId);
    Task<BaseResponse<FileAttachmentModel?>> GetByIdAsync(int id);
    Task<BaseResponse<TPaging<List<FileAttachmentModel>>>> GetAllAsync(BaseFilterModel filter);
    Task<BaseResponse<string>> UploadFileAsync(Stream fileStream, string fileName, string contentType, int actorId);
    Task<BaseResponse<bool>> DeleteFileAsync(string filePath);
}

public class FileAttachmentService : IFileAttachmentService
{

    public FileAttachmentService()
    {
    }

    public Task<BaseResponse<int>> UpsertAsync(FileAttachmentModel model)
    {
        throw new NotImplementedBusinessException("FileAttachmentService chưa được implement");
    }

    public Task<BaseResponse<bool>> DeleteAsync(int id, int actorId)
    {
        throw new NotImplementedBusinessException("FileAttachmentService chưa được implement");
    }

    public Task<bool> ValidateAttachmentsAsync(List<string> filePaths)
    {
        throw new NotImplementedBusinessException("FileAttachmentService chưa được implement");
    }

    public Task<List<string>> ProcessAttachmentsAsync(List<string> filePaths)
    {
        throw new NotImplementedBusinessException("FileAttachmentService chưa được implement");
    }

    public Task<BaseResponse<FileAttachmentModel?>> GetByIdAsync(int id)
    {
        throw new NotImplementedBusinessException("FileAttachmentService chưa được implement");
    }

    public Task<BaseResponse<TPaging<List<FileAttachmentModel>>>> GetAllAsync(BaseFilterModel filter)
    {
        throw new NotImplementedBusinessException("FileAttachmentService chưa được implement");
    }

    public Task<BaseResponse<string>> UploadFileAsync(Stream fileStream, string fileName, string contentType, int actorId)
    {
        throw new NotImplementedBusinessException();
    }

    public Task<BaseResponse<bool>> DeleteFileAsync(string filePath)
    {
        throw new NotImplementedBusinessException();
    }
}