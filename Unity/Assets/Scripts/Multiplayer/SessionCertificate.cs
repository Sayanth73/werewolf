using System;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.IO;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.X509;
using Org.BouncyCastle.Crypto.Operators;
using Org.BouncyCastle.Pkcs;
using Org.BouncyCastle.Asn1.Pkcs;

namespace Werewolf.Multiplayer
{
    public sealed class SessionCertificate : IDisposable
    {
        public X509Certificate2 Certificate { get; }
        public byte[] Fingerprint { get; }
        public string Backend { get; }

        private SessionCertificate(X509Certificate2 certificate, string backend)
        {
            if (!certificate.HasPrivateKey) throw new CryptographicException("Session certificate has no private key");
            Certificate = certificate;
            Backend = backend;
            using (var sha = SHA256.Create()) Fingerprint = sha.ComputeHash(certificate.RawData);
        }

        public static SessionCertificate Create()
        {
            try
            {
                using (var rsa = RSA.Create(2048))
                {
                    var request = new CertificateRequest("CN=Werewolf Private Lobby", rsa,
                        HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
                    request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
                    request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
                    var generated = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddHours(24));
                    try
                    {
                        var pfx = generated.Export(X509ContentType.Pfx);
                        return new SessionCertificate(new X509Certificate2(pfx, (string)null,
                            X509KeyStorageFlags.Exportable | X509KeyStorageFlags.EphemeralKeySet), "CertificateRequest");
                    }
                    finally { generated.Dispose(); }
                }
            }
            catch (PlatformNotSupportedException) { return CreateWithBouncyCastle(); }
            catch (CryptographicException) { return CreateWithBouncyCastle(); }
        }

        private static SessionCertificate CreateWithBouncyCastle()
        {
            var random = new SecureRandom();
            var keyGenerator = new RsaKeyPairGenerator();
            keyGenerator.Init(new KeyGenerationParameters(random, 2048));
            var pair = keyGenerator.GenerateKeyPair();
            var name = new X509Name("CN=Werewolf Private Lobby");
            var generator = new X509V3CertificateGenerator();
            generator.SetSerialNumber(new BigInteger(128, random).Abs());
            generator.SetIssuerDN(name);
            generator.SetSubjectDN(name);
            generator.SetNotBefore(DateTime.UtcNow.AddMinutes(-5));
            generator.SetNotAfter(DateTime.UtcNow.AddHours(24));
            generator.SetPublicKey(pair.Public);
            generator.AddExtension(X509Extensions.BasicConstraints, true, new BasicConstraints(false));
            generator.AddExtension(X509Extensions.KeyUsage, true, new KeyUsage(KeyUsage.DigitalSignature));
            var certificate = generator.Generate(new Asn1SignatureFactory("SHA256WITHRSA", pair.Private, random));
            var store = new Pkcs12StoreBuilder()
                .SetCertAlgorithm(PkcsObjectIdentifiers.PbeWithShaAnd3KeyTripleDesCbc)
                .SetKeyAlgorithm(PkcsObjectIdentifiers.PbeWithShaAnd3KeyTripleDesCbc)
                .SetUseDerEncoding(true)
                .SetEnableOracleTrustedKeyUsage(false)
                .Build();
            var entry = new X509CertificateEntry(certificate);
            store.SetKeyEntry("session", new AsymmetricKeyEntry(pair.Private), new[] { entry });
            var password = Guid.NewGuid().ToString("N").ToCharArray();
            using (var memory = new MemoryStream())
            {
                store.Save(memory, password, random);
                return new SessionCertificate(new X509Certificate2(memory.ToArray(), new string(password),
                    X509KeyStorageFlags.DefaultKeySet), "BouncyCastle.Cryptography/2.7.0");
            }
        }

        public void Dispose() { Certificate.Dispose(); }
    }
}
