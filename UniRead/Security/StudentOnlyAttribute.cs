using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace UniRead.Security
{
    public class StudentOnlyAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (context.HttpContext.User.IsInRole(LoginTicket.AdminRole))
            {
                context.Result = new RedirectToActionResult("Analytics", "Admin", null);
            }
        }
    }
}
