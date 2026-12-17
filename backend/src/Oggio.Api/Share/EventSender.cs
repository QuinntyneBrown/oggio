using Microsoft.AspNetCore.DataProtection;
using System.Security.Cryptography;

namespace Oggio.Api.Share;

internal static class EventSender
{
    private static ITimeLimitedDataProtector Protector(IDataProtectionProvider provider, string address) =>
        provider.CreateProtector("Oggio.EventSender.v1", address).ToTimeLimitedDataProtector();

    public static string Sign(IDataProtectionProvider provider, string address, string sender) =>
        Protector(provider, address).Protect(sender.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[0], TimeSpan.FromDays(31));

    public static string? Read(IDataProtectionProvider provider, string address, string token)
    {
        if (token.Length > 1024) return null;
        try { return Protector(provider, address).Unprotect(token); }
        catch (CryptographicException) { return null; }
        catch (FormatException) { return null; }
    }
}
