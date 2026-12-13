using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace Project_OLDR.src
{
    public static class OpenSsl
    {
        public static string EncryptString(string plainText, string secretKey)
        {
            using (Aes aes = CreateAes(secretKey))
            using (ICryptoTransform encryptor = aes.CreateEncryptor())
            {
                byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
                byte[] cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
                return Convert.ToBase64String(cipherBytes);
            }
        }

        public static string DecryptString(string cipherBase64, string secretKey)
        {
            using (Aes aes = CreateAes(secretKey))
            using (ICryptoTransform decryptor = aes.CreateDecryptor())
            {
                byte[] cipherBytes = Convert.FromBase64String(cipherBase64);
                byte[] plainBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
                return Encoding.UTF8.GetString(plainBytes);
            }
        }

        public static XDocument LoadAndDecryptEmbeddedConfig(string resourceName, string secretKey)
        {
            using (Stream stream = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                    throw new FileNotFoundException($"The embedded resource '{resourceName}' was not found.");

                using (StreamReader reader = new StreamReader(stream))
                {
                    string encryptedContent = reader.ReadToEnd().Trim();
                    string decryptedXml = DecryptString(encryptedContent, secretKey);
                    return XDocument.Parse(decryptedXml);
                }
            }
        }

        private static Aes CreateAes(string secretKey)
        {
            Aes aes = Aes.Create();
            aes.KeySize = 256;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key = PrepareKey(secretKey);
            aes.IV = new byte[16];
            return aes;
        }

        private static byte[] PrepareKey(string password)
        {
            byte[] keyBytes = Encoding.UTF8.GetBytes(password);
            byte[] fixedKey = new byte[32];
            Array.Copy(keyBytes, fixedKey, Math.Min(keyBytes.Length, 32));
            return fixedKey;
        }
    }
}
