using System.Security.Claims;

namespace pharmacy_management_system.Services
{
    public class CurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(
            IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public int GetUserId()
        {
            var user = _httpContextAccessor.HttpContext?.User;

            var id = user?.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (user?.Identity?.IsAuthenticated != true ||
                !int.TryParse(id, out int userId) ||
                userId <= 0)
            {
                throw new UnauthorizedAccessException(
                    "Utilisateur non authentifié.");
            }

            return userId;
        }

        public string GetUserName()
        {
            return _httpContextAccessor.HttpContext?
                .User.Identity?.Name ?? string.Empty;
        }

        public EmployeOperation GetEmployee() => new(GetUserId(), GetUserName());

        public string GetUserRole()
        {
            return _httpContextAccessor.HttpContext?
                .User.FindFirstValue(ClaimTypes.Role)
                ?? string.Empty;
        }
    }
}
