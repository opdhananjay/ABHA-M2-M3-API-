using System;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Services.Interfaces;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Math.EC.Rfc7748;

namespace WEBABDMM2API.Services.Implementations
{
    public class EncryptionService : IEncryptionService
    {
        public async Task<string> EncryptAsync(
     string payload,
     KeyMaterial keyMaterial)
        {
            Console.WriteLine("EncryptAsync called");
            var generatedSharedSecret = GenerateSharedSecret(
                keyMaterial.DhPublicKey);
            if (string.IsNullOrWhiteSpace(payload))
                throw new ArgumentException("Payload is empty");

            if (keyMaterial == null)
                throw new ArgumentNullException(nameof(keyMaterial));

            if (keyMaterial.DhPublicKey == null)
                throw new ArgumentException("DhPublicKey is missing");

            if (string.IsNullOrWhiteSpace(keyMaterial.Curve))
                throw new ArgumentException("Curve is missing");

            if (string.IsNullOrWhiteSpace(keyMaterial.Nonce))
                throw new ArgumentException("Nonce is missing");

            var sharedSecret = GenerateSharedSecret(
     keyMaterial.DhPublicKey);

            var aesKey = DeriveAesKey(
                sharedSecret,
                keyMaterial.Nonce);

            var encryptedPayload = EncryptPayload(
                payload,
                aesKey);

            return await Task.FromResult(
                encryptedPayload);
        }

        private byte[] GenerateSharedSecret(
    DhPublicKey publicKey)
        {
            Console.WriteLine("GenerateSharedSecret called");
            Console.WriteLine(
            $"Public Key Value: {publicKey.KeyValue}");
            var privateKey = new byte[32];
            var publicKeyBytes = new byte[32];
            var sharedSecret = new byte[32];

            return sharedSecret;
        }

        private byte[] DeriveAesKey(
      byte[] sharedSecret,
      string nonce)
        {
            Console.WriteLine("DeriveAesKey called");
            return new byte[32];
        }

        private string EncryptPayload(
     string payload,
     byte[] aesKey)
        {
            Console.WriteLine("EncryptPayload called");
            return Convert.ToBase64String(
                System.Text.Encoding.UTF8.GetBytes(payload));
        }
    }
}