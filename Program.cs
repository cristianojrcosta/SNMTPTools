using SNMPTools;
using System;
using System.Threading.Tasks;

class Program
{
    static async Task Main(string[] args)
    {
        var net = new NetworkTools();

        // -------------------------
        // 1️⃣ TCP Port Check
        // -------------------------
        Console.Write("Enter host for TCP port check: ");
        string tcpHost = Console.ReadLine();

        Console.Write("Enter port number: ");
        int tcpPort = int.TryParse(Console.ReadLine(), out var port) ? port : 80;

        Console.Write("Enter timeout in ms: ");
        int tcpTimeout = int.TryParse(Console.ReadLine(), out var tOut) ? tOut : 2000;

        var (open, portTime) = await net.CheckPortOpenAsync(tcpHost, tcpPort, tcpTimeout);
        Console.WriteLine($"Port {tcpPort} open: {open}, Time: {portTime} ms\n");

        // -------------------------
        // 2️⃣ DNS Resolve
        // -------------------------
        Console.Write("Enter hostname to resolve: ");
        string dnsHost = Console.ReadLine();

        var ips = await net.DnsResolveAsync(dnsHost);
        Console.WriteLine($"Resolved IPs: {string.Join(", ", ips)}\n");

        // -------------------------
        // 3️⃣ HTTP Status
        // -------------------------
        Console.Write("Enter URL for HTTP status check: ");
        string url = Console.ReadLine();

        Console.Write("Enter timeout in ms: ");
        int httpTimeout = int.TryParse(Console.ReadLine(), out var hOut) ? hOut : 3000;

        var (ok, code, rtt) = await net.GetHttpStatusAsync(url, httpTimeout);
        Console.WriteLine($"HTTP OK: {ok}, Status: {code}, Time: {rtt} ms\n");

        // -------------------------
        // 4️⃣ Traceroute
        // -------------------------
        Console.Write("Enter host for traceroute: ");
        string traceHost = Console.ReadLine();

        Console.Write("Enter max hops (default 30): ");
        int maxHops = int.TryParse(Console.ReadLine(), out var hops) ? hops : 30;

        Console.Write("Enter timeout per hop in ms (default 3000): ");
        int traceTimeout = int.TryParse(Console.ReadLine(), out var hopTimeout) ? hopTimeout : 3000;

        var route = await net.TracerouteAsync(traceHost, maxHops, traceTimeout);
        Console.WriteLine("Traceroute result:");
        Console.WriteLine(string.Join("\n", route));
    }
}
