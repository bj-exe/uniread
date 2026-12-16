using System;
using System.Security.Cryptography;

namespace UniRead.Security
{
    public static class PasswordHasher
    {
        private const int Iterations = 100000;

        public static void Hash(string password, out string hash, out string salt)
        {
            byte[] saltBytes = new byte[16];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(saltBytes);
            }
            hash = Convert.ToBase64String(Derive(password, saltBytes));
            salt = Convert.ToBase64String(saltBytes);
        }

        public static bool Verify(string password, string hash, string salt)
        {
            byte[] expected = Convert.FromBase64String(hash);
            byte[] actual = Derive(password, Convert.FromBase64String(salt));
            if (expected.Length != actual.Length) return false;

            int difference = 0;
            for (int i = 0; i < expected.Length; i++)
            {
                difference |= expected[i] ^ actual[i];
            }
            return difference == 0;
        }

        private static byte[] Derive(string password, byte[] salt)
        {
            using (Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
            {
                return pbkdf2.GetBytes(32);
            }
        }
    }
}
