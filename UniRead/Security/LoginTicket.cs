using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using UniRead.Models;

namespace UniRead.Security
{
    public static class LoginTicket
    {
        public const string AdminRole = "Admin";
        public const string StudentRole = "Student";
        private const string RememberClaim = "UniRead.Remember";

        public static Task SignInAsync(HttpContext http, UserAccount user, bool remember)
        {
            List<Claim> claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString(CultureInfo.InvariantCulture)),
                new Claim(ClaimTypes.Name, user.SchoolEmail),
                new Claim(ClaimTypes.GivenName, user.FirstName ?? ""),
                new Claim(ClaimTypes.Role, user.IsAdmin ? AdminRole : StudentRole),
                new Claim(RememberClaim, remember ? "1" : "0")
            };

            ClaimsIdentity identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            AuthenticationProperties properties = new AuthenticationProperties { IsPersistent = remember };
            if (remember) properties.ExpiresUtc = DateTimeOffset.UtcNow.AddHours(24);

            return http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity), properties);
        }

        public static Task SignOutAsync(HttpContext http)
        {
            return http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }

        internal static bool IsRemembered(ClaimsPrincipal user)
        {
            Claim claim = user.FindFirst(RememberClaim);
            return claim != null && claim.Value == "1";
        }
    }

    public static class UserPrincipalExtensions
    {
        public static int UserId(this ClaimsPrincipal user)
        {
            Claim claim = user.FindFirst(ClaimTypes.NameIdentifier);
            int id;
            return claim != null && int.TryParse(claim.Value, out id) ? id : 0;
        }

        public static string FirstName(this ClaimsPrincipal user)
        {
            Claim claim = user.FindFirst(ClaimTypes.GivenName);
            return claim == null ? "" : claim.Value;
        }

        public static bool IsAdmin(this ClaimsPrincipal user)
        {
            return user.IsInRole(LoginTicket.AdminRole);
        }

        public static bool RememberedLogin(this ClaimsPrincipal user)
        {
            return LoginTicket.IsRemembered(user);
        }
    }
}
