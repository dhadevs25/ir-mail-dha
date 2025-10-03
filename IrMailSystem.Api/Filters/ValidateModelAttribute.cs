using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using IrMailSystem.Shared.Models;
using System.Net;

namespace IrMailSystem.Api.Filters
{
    public class ValidateModelAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (!context.ModelState.IsValid)
            {
                var errors = context.ModelState
                    .Where(x => x.Value != null && x.Value.Errors.Count > 0)
                    .SelectMany(kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage))
                    .ToList();

                var response = new BaseResponse<object>
                {
                    Success = false,
                    Message = "Validation failed",
                    MessageCode = errors?.FirstOrDefault(),
                    Code = (int)HttpStatusCode.BadRequest,
                    Errors = errors,
                };

                context.Result = new JsonResult(response)
                {
                    StatusCode = (int)HttpStatusCode.BadRequest
                };
            }
        }
    }
}
