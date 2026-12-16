using Microsoft.AspNetCore.Authorization;

namespace UniRead.Security
{
    // Not signed in -> redirected to /Login. Signed in as a student -> redirected to
    // the home page (see AccessDeniedPath in Program.cs).
    public class AdminOnlyAttribute : AuthorizeAttribute
    {
        public AdminOnlyAttribute()
        {
            Roles = LoginTicket.AdminRole;
        }
    }
}
