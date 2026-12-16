using System.Net;
using MaxMind.Db;

namespace Oggio.Api.Accounts;

/// <summary>L2-162, L2-198: use only the approximate city at sign-in. No address leaves this process.</summary>
public sealed class DeviceCity : IDisposable
{
    private readonly Reader? ipv4;
    private readonly Reader? ipv6;

    public DeviceCity(IConfiguration settings)
    {
        // Share the read-only memory maps between sessions. Local checkouts need no download.
        if (settings["Accounts:CityDatabase"] is not { Length: > 0 } folder) return;
        ipv4 = Open(Path.Combine(folder, "dbip-city-ipv4.mmdb"));
        ipv6 = Open(Path.Combine(folder, "dbip-city-ipv6.mmdb"));
    }

    private static Reader? Open(string path)
    {
        try { return new Reader(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDatabaseException)
        {
            return null;
        }
    }

    public string? From(string address)
    {
        if (!IPAddress.TryParse(address, out var ip)) return null;
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (IPAddress.IsLoopback(ip) || ip.IsIPv6LinkLocal || ip.IsIPv6UniqueLocal ||
            ip.IsIPv6SiteLocal || ip.IsIPv6Multicast || ip.Equals(IPAddress.IPv6Any)) return null;
        if (ip.GetAddressBytes() is [var a, var b, _, _] &&
            (a is 0 or 10 or >= 224 || (a, b) is (172, >= 16 and <= 31) or (192, 168) or (169, 254) or (100, >= 64 and <= 127)))
            return null;

        var reader = ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? ipv4 : ipv6;
        try
        {
            var city = reader?.Find<Place>(ip)?.City?.Trim();
            return city is { Length: > 0 and <= 100 } && !city.Any(char.IsControl) ? city : null;
        }
        catch (InvalidDatabaseException) { return null; }
    }

    // The dataset also contains coordinates, postal codes and other fields. Decode only city.
    internal sealed class Place
    {
        [MapKey("city")] public string? City { get; init; }
    }

    public void Dispose()
    {
        ipv4?.Dispose();
        ipv6?.Dispose();
    }
}
