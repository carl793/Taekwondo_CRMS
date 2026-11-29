using System.Security.Cryptography;
using System.Text;
using NTA.APPLICATION.Cloud;

namespace NTA_CRMS.Infrastructure;

/// <summary>
/// Protects the branch's sync key with Windows DPAPI (machine scope): the value stored in the
/// database can only be decrypted on this PC, so a copied database file doesn't leak the key.
/// </summary>
internal sealed class DpapiProtector : ISecretProtector
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("NTA-CRMS branch sync key v1");

    public string Protect(string secret) =>
        Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(secret), Entropy, DataProtectionScope.LocalMachine));

    public string Unprotect(string protectedSecret) =>
        Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(protectedSecret), Entropy, DataProtectionScope.LocalMachine));
}
