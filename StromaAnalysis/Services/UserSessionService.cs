using StromaAnalysis.Models;
using System.Linq;

namespace StromaAnalysis.Services
{
    public static class UserSessionService
    {
        private static User? _currentUser;

        public static User? CurrentUser
        {
            get => _currentUser;
            private set => _currentUser = value;
        }

        public static bool IsLoggedIn => _currentUser != null;

        public static void Login(User user)
        {
            _currentUser = user;
        }

        public static void Logout()
        {
            _currentUser = null;
        }

        public static bool HasRole(string roleName)
        {
            if (_currentUser == null || _currentUser.Roles == null)
            {
                return false;
            }
            return _currentUser.Roles.Contains(roleName);
        }

        public static bool IsAdmin()
        {
            return HasRole("Администратор");
        }
    }
}