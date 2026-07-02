using System.Security.Cryptography;
using System.Text;

namespace Shared.security
{
    public static class SecurityService
    {
        public static byte[] GenerateAesKey()
        {
            using var aes = Aes.Create();
            aes.KeySize = 256;
            aes.GenerateKey();
            return aes.Key;
        }

        public static (string ciphertext, string iv) EncryptPayload(string plaintext, byte[] key)
        {
            using var aes = Aes.Create();
            aes.Key = key;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.GenerateIV();

            using var enc = aes.CreateEncryptor();
            var data = Encoding.UTF8.GetBytes(plaintext);
            var cipher = enc.TransformFinalBlock(data, 0, data.Length);

            return (Convert.ToBase64String(cipher), Convert.ToBase64String(aes.IV));
        }

        public static string DecryptPayload(string ciphertext, byte[] key, string iv)
        {
            using var aes = Aes.Create();
            aes.Key = key;
            aes.IV = Convert.FromBase64String(iv);
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using var dec = aes.CreateDecryptor();
            var cipher = Convert.FromBase64String(ciphertext);
            var plain = dec.TransformFinalBlock(cipher, 0, cipher.Length);

            return Encoding.UTF8.GetString(plain);
        }

        public static (string privateKeyXml, string publicKeyXml) GenerateRsaKeyPair()
        {
            using var rsa = RSA.Create(2048);
            return (rsa.ToXmlString(true), rsa.ToXmlString(false));
        }

        public static string EncryptAesKey(byte[] aesKey, string publicKeyXml)
        {
            using var rsa = RSA.Create();
            rsa.FromXmlString(publicKeyXml);
            return Convert.ToBase64String(rsa.Encrypt(aesKey, RSAEncryptionPadding.OaepSHA256));
        }

        public static byte[] DecryptAesKey(string encryptedKey, string privateKeyXml)
        {
            using var rsa = RSA.Create();
            rsa.FromXmlString(privateKeyXml);
            return rsa.Decrypt(Convert.FromBase64String(encryptedKey), RSAEncryptionPadding.OaepSHA256);
        }

        public static (ECDsa key, string publicKeyBase64) GenerateEcdsaKeyPair()
        {
            var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            return (key, Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()));
        }

        public static string Sign(string data, ECDsa privateKey)
        {
            var bytes = Encoding.UTF8.GetBytes(data);
            return Convert.ToBase64String(privateKey.SignData(bytes, HashAlgorithmName.SHA256));
        }

        public static bool Verify(string data, string signature, string publicKeyBase64)
        {
            try
            {
                using var ecdsa = ECDsa.Create();
                ecdsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKeyBase64), out _);
                var bytes = Encoding.UTF8.GetBytes(data);
                return ecdsa.VerifyData(bytes, Convert.FromBase64String(signature), HashAlgorithmName.SHA256);
            }
            catch { return false; }
        }
    }
}
