using System;
using System.Security.Cryptography;
using System.Text;

namespace MiniGit
{
    /// <summary>
    /// Helper class to handle SHA1 hashing of file contents and commit metadata.
    /// </summary>
    public static class HashHelper
    {
        /// <summary>
        /// Generates a SHA1 hash of the given string content.
        /// </summary>
        /// <param name="content">The text content to hash.</param>
        /// <returns>A 40-character lowercase hexadecimal string representing the SHA1 hash.</returns>
        public static string GenerateHash(string content)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            using (SHA1 sha1 = SHA1.Create())
            {
                // Convert content to byte array using UTF8 encoding
                byte[] inputBytes = Encoding.UTF8.GetBytes(content);
                
                // Compute the SHA1 hash
                byte[] hashBytes = sha1.ComputeHash(inputBytes);
                
                // Convert the byte array to a hexadecimal string
                StringBuilder sb = new StringBuilder();
                foreach (byte b in hashBytes)
                {
                    sb.Append(b.ToString("x2"));
                }
                
                return sb.ToString();
            }
        }
    }
}
