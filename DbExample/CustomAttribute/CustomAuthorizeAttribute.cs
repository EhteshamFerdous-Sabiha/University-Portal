using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Security.Claims;

namespace DbExample.CustomAttribute
{
    /// <summary>
    /// Custom Authorization Filter (Module 10):
    /// Checks Cookie authentication (User.Identity.IsAuthenticated)
    /// and Session role (with Claims as backup).
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public class CustomAuthorizeAttribute : Attribute, IAuthorizationFilter
    {
        private readonly string[] _roles;

        public CustomAuthorizeAttribute(params string[] roles)
        {
            _roles = roles;
        }

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var httpContext = context.HttpContext;

            // 1. Check if user is authenticated via Cookie
            var isAuthenticated = httpContext.User.Identity?.IsAuthenticated ?? false;
            if (!isAuthenticated)
            {
                context.Result = new RedirectToActionResult("Login", "Credential", new
                {
                    returnUrl = httpContext.Request.Path + httpContext.Request.QueryString
                });
                return;
            }

            // 2. Check Session role (with ClaimTypes.Role as backup) if roles are specified
            if (_roles.Length > 0)
            {
                var sessionRole = httpContext.Session.GetString("role")
                                  ?? httpContext.User.FindFirst(ClaimTypes.Role)?.Value
                                  ?? string.Empty;

                bool hasRole = _roles.Any(r => r.Equals(sessionRole, StringComparison.OrdinalIgnoreCase));
                if (!hasRole)
                {
                    context.Result = new RedirectToActionResult("Denied", "Credential", null);
                    return;
                }
            }
        }
    }
}
