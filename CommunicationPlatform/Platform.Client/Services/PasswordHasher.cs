using System.Security.Cryptography;
using System.Text;

namespace Platform.Client.Services
{
    /// <summary>
    /// 密码哈希工具：随机 salt + SHA256，存储格式 "{saltBase64}:{hashBase64}"。
    /// 无第三方依赖，适用于本项目本地账号体系。
    /// </summary>
    public static class PasswordHasher
    {
        public static string Hash(string password)
        {
            if (password is null)
                throw new ArgumentNullException(nameof(password));

            var salt = RandomNumberGenerator.GetBytes(16);
            var hash = SHA256.HashData(Combine(salt, Encoding.UTF8.GetBytes(password)));
            return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
        }

        public static bool Verify(string password, string? stored)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(stored))
                return false;

            var parts = stored.Split(':');
            if (parts.Length != 2)
                return false;

            byte[] salt;
            byte[] expected;
            try
            {
                salt = Convert.FromBase64String(parts[0]);
                expected = Convert.FromBase64String(parts[1]);
            }
            catch (FormatException)
            {
                return false;
            }

            var actual = SHA256.HashData(Combine(salt, Encoding.UTF8.GetBytes(password)));
            return CryptographicOperations.FixedTimeEquals(expected, actual);
        }

        private static byte[] Combine(byte[] a, byte[] b)
        {
            var result = new byte[a.Length + b.Length];
            Buffer.BlockCopy(a, 0, result, 0, a.Length);
            Buffer.BlockCopy(b, 0, result, a.Length, b.Length);
            return result;
        }
    }
}
