namespace _423_Marketplace_Zhalyuk
{
    // Текущий пользователь приложения. Используется для проверки доступа к разделам.
    public static class RoleSession
    {
        public static int? UserId { get; private set; }
        public static string UserName { get; private set; }
        public static string RoleName { get; private set; }

        public static bool IsLoggedIn { get { return UserId.HasValue; } }

        public static void SignIn(User user)
        {
            if (user == null) return;
            UserId = user.ID;
            UserName = user.FIO;
            RoleName = user.Role == null ? "" : user.Role.Name;
        }

        public static void SignOut()
        {
            UserId = null;
            UserName = null;
            RoleName = null;
        }

        public static bool HasRole(string role)
        {
            return IsLoggedIn && RoleName == role;
        }
    }
}
