using Shared.security;

namespace IngestionService.Services
{
    public class RsaKeyService
    {
        public string PrivateKeyXml { get; }
        public string PublicKeyXml { get; }

        public RsaKeyService(IConfiguration config)
        {
            var priv = config["Rsa:PrivateKey"];
            var pub  = config["Rsa:PublicKey"];

            if (!string.IsNullOrWhiteSpace(priv) && !string.IsNullOrWhiteSpace(pub))
            {
                PrivateKeyXml = priv;
                PublicKeyXml  = pub;
                Console.WriteLine("[RsaKeyService] RSA key pair loaded from config.");
            }
            else
            {
                (PrivateKeyXml, PublicKeyXml) = SecurityService.GenerateRsaKeyPair();
                Console.WriteLine("[RsaKeyService] Generated new RSA key pair (not persisted).");
                Console.WriteLine("               Add Rsa:PrivateKey and Rsa:PublicKey to appsettings to reuse across restarts.");
            }
        }
    }
}
