using IrMailSystem.Shared.Constants;
using System.Net;

namespace IrMailSystem.Shared.Models
{
    public class BaseResponse<T>
    {
        public bool Success { get; set; } = true;

        public string? Message { get; set; }

        public string? MessageCode { get; set; } = MessageCodes.Common.Success;

        public int Code { get; set; } = (int)HttpStatusCode.OK;

        public List<string>? Errors { get; set; } = null;

        public T? Data { get; set; }
    }
}
