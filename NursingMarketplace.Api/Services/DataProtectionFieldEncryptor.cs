using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using NursingMarketplace.Business.Common;

namespace NursingMarketplace.Api.Services;

public sealed class DataProtectionFieldEncryptor : IFieldEncryptor
{
    private const string ProtectorPurpose = "NursingMarketplace.PatientData.v1";

    private readonly IDataProtector _protector;

    public DataProtectionFieldEncryptor(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector(ProtectorPurpose);
    }

    public string? Encrypt(string? plaintext)
    {
        if (string.IsNullOrEmpty(plaintext))
        {
            return plaintext;
        }

        return _protector.Protect(plaintext);
    }

    public string? Decrypt(string? ciphertext)
    {
        if (string.IsNullOrEmpty(ciphertext))
        {
            return ciphertext;
        }

        try
        {
            return _protector.Unprotect(ciphertext);
        }
        catch (CryptographicException)
        {
            throw new InvalidOperationException(
                "The stored patient data could not be decrypted.");
        }
    }
}
