using BCrypt.Net;

namespace UniversityExamSystem.Services
{
    public interface IAuthService
    {
        string HashPassword(string password);
        bool VerifyPassword(string password, string hash);
    }

    public class AuthService : IAuthService
    {
        public string HashPassword(string password)
        {
            return BCrypt.Net.BCrypt.HashPassword(password, workFactor: 11);
        }
        public bool VerifyPassword(string password, string hash)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(hash)) return false;

                // Purane students: password BCrypt me save hai
                if (hash.StartsWith("$2"))
                    return BCrypt.Net.BCrypt.Verify(password, hash);

                // Naye students: password normal text me save hai
                return string.Equals(password, hash, StringComparison.Ordinal);
            }
            catch
            {
                return false;
            }
        }
        /*       public bool VerifyPassword(string password, string hash)
               {
                   try
                   {
                       if (string.IsNullOrWhiteSpace(hash)) return false;
                       return BCrypt.Net.BCrypt.Verify(password, hash);
                   }
                   catch
                   {
                       return false;
                   }
               }*/
    }
}
