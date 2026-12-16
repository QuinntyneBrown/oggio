using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;

namespace Oggio.Infrastructure.Discovery;

public static partial class PublicPublisher
{
    [GeneratedRegex(@"^(?:ical|format|type|page|view|lang|category|calendar|feed|output|limit|start|end)=[a-z0-9_.%-]{1,64}$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PublicParameter();

    public static bool Address(string? value) => Facts.PublicLink(value) && new Uri(value!) is { Fragment: "" } uri &&
        (uri.Query == "" || uri.Query[1..].Split('&').All(p => PublicParameter().IsMatch(p)));

    public static bool Routable(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        var b = ip.GetAddressBytes();
        if (b.Length == 16)
            return (b[0] & 0xe0) == 0x20 && !(b[0] == 0x20 &&
                (b[1] == 2 || b[1] == 1 && (b[2] < 2 || b[2] == 0xd && b[3] == 0xb8))) &&
                !(b[0] == 0x3f && (b[1] & 0xf0) == 0xf0);
        return b[0] is > 0 and < 224 and not 10 and not 127 &&
            !(b[0] == 100 && b[1] is >= 64 and <= 127 ||
              b[0] == 169 && b[1] == 254 || b[0] == 172 && b[1] is >= 16 and <= 31 ||
              b[0] == 192 && (b[1] == 168 || b[1] == 0 && b[2] is 0 or 2 || b[1] == 88 && b[2] == 99) ||
              b[0] == 198 && (b[1] is 18 or 19 || b[1] == 51 && b[2] == 100) ||
              b[0] == 203 && b[1] == 0 && b[2] == 113 ||
              ip.Equals(IPAddress.Parse("168.63.129.16")));
    }

    public static async ValueTask<Stream> Connect(SocketsHttpConnectionContext context, CancellationToken token)
    {
        var endpoint = context.DnsEndPoint;
        if (endpoint.Port != 443 || !Facts.PublicLink(context.InitialRequestMessage.RequestUri?.AbsoluteUri))
            throw new HttpRequestException("Blocked destination");
        var addresses = await Dns.GetHostAddressesAsync(endpoint.Host, token);
        if (addresses.Length == 0 || !addresses.All(Routable)) throw new HttpRequestException("Blocked destination");
        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(addresses, endpoint.Port, token);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch { socket.Dispose(); throw; }
    }
}
