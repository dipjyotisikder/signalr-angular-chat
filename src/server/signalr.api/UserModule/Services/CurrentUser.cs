using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace SignalR.Api.UserModule.Services
{
    /// <summary>
    /// Class for current user object.
    /// </summary>
    public class CurrentUser : ICurrentUser
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        /// <summary>
        /// Initializes a new instance of the <see cref="CurrentUser"/> class.
        /// </summary>
        /// <param name="httpContextAccessor">Gives access to the current request.</param>
        public CurrentUser(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        /// <inheritdoc/>
        public int Id => int.TryParse(_httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out int id) ? id : 0;
    }
}
