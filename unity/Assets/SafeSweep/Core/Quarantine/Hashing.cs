using System.Security.Cryptography;
using System.Text;

namespace SafeSweep.Core.Quarantine
{
    /// <summary>Content hashing, used to prove a restored file is byte-identical to the original.</summary>
    public static class Hashing
    {
        public static string Sha256(byte[] content)
        {
            if (content == null) return string.Empty;
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(content);
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
