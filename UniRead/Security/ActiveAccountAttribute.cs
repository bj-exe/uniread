using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using UniRead.Data;
using UniRead.Models;

namespace UniRead.Security
{
    // Registered globally in Program.cs: signs out suspended/deleted accounts and
    // supplies the unread-message badge shown in the navbar.
    public class ActiveAccountAttribute : ActionFilterAttribute
    {
        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var user = context.HttpContext.User;
            if (user.Identity != null && user.Identity.IsAuthenticated)
            {
                UserAccount account = UserRepository.GetById(user.UserId());
                if (account == null || !account.IsActive)
                {
                    await LoginTicket.SignOutAsync(context.HttpContext);
                    context.Result = new RedirectToActionResult("Login", "Account", null);
                    return;
                }
            }
            await next();
        }

        public override void OnResultExecuting(ResultExecutingContext context)
        {
            var user = context.HttpContext.User;
            if (user.Identity == null || !user.Identity.IsAuthenticated || user.IsAdmin()) return;
            if (!(context.Result is ViewResult)) return;

            Controller controller = context.Controller as Controller;
            if (controller != null)
            {
                controller.ViewBag.UnreadCount = MessageRepository.GetUnreadCount(user.UserId());
            }
        }
    }
}
