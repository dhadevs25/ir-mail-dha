using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using IrMailSystem.Api.Helpers;
using IrMailSystem.Shared;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using IrMailSystem.Shared.Models;
using IrMailSystem.Shared.Constants;
using System.Net;

namespace IrMailSystem.Api.Filters
{
    public class AuthenActiveUserAttribute : TypeFilterAttribute
    {
        /// <summary>
        /// Constructor for AuthenActiveUserAttribute
        /// </summary>
        /// <param name="check">Bỏ không check</param>
        public AuthenActiveUserAttribute(bool check = true)
            : base(typeof(ActiveUserFilterImpl))
        {
            Arguments = new object[] { check };
        }

        private class ActiveUserFilterImpl : IAsyncActionFilter
        {
            private readonly IrMailSystemDbContext _db;
            private readonly bool check;
            public ActiveUserFilterImpl(IrMailSystemDbContext db, bool check = true)
            {
                _db = db;
                this.check = check;
            }

            public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
            {
                if (!check)
                {
                    await next();
                    return;
                }

                var httpContext = context.HttpContext;
                var userId = httpContext.GetUserId();
                if (userId == null)
                {
                    context.Result = new UnauthorizedObjectResult(new BaseResponse<object>
                    {
                        Success = false,
                        Message = "Không xác định userId",
                        MessageCode = MessageCodes.Common.Unauthorized,
                        Code = (int)HttpStatusCode.Unauthorized,
                    });
                    return;
                }
                var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted);
                if (user == null || !user.Active)
                {
                    context.Result = new ForbidResult();
                    return;
                }
                await next();
            }
        }
    }
}