using System.Security.Cryptography;
using System.Text;

namespace DataBrokerFingerprint.Engine;

internal static class GravatarLookup
{
    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public static string Md5Hex(string email)
    {
        var bytes = Encoding.UTF8.GetBytes(NormalizeEmail(email));
#pragma warning disable CA5351
        var hash = MD5.HashData(bytes);
#pragma warning restore CA5351
        return Convert.ToHexStringLower(hash);
    }

    public static string Sha256Hex(string email)
    {
        var bytes = Encoding.UTF8.GetBytes(NormalizeEmail(email));
        return Convert.ToHexStringLower(SHA256.HashData(bytes));
    }

    public static Uri AvatarUri(string hash) =>
        new($"https://www.gravatar.com/avatar/{hash}?d=404");

    public static Uri ProfileUri(string hash) =>
        new($"https://gravatar.com/{hash}");
}
