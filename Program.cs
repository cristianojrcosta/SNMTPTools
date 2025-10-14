using SNMPTools;
using System;
using System.Threading.Tasks;

class Program
{
    static async Task Main(string[] args)
    {
    /*    Console.WriteLine("=== SNMPTools Diagnostic Console ===\n");

        string secureGateway = Environment.GetEnvironmentVariable("SECURE_GATEWAY");
        if (!string.IsNullOrEmpty(secureGateway))
            Console.WriteLine($"🔒 Secure Gateway in use: {secureGateway}\n");
        else
            Console.WriteLine("ℹ️ No SECURE_GATEWAY environment variable configured.\n");

        // ✅ Works now (NetworkTools is public and top-level)
        var net = new SNMPTools.SNMPTools;

        // -------------------------
        // 1️⃣ TCP Port Check
        // -------------------------
        Console.Write("Enter host for TCP port check (e.g. secure-gateway or domain): ");
        string tcpHost = Console.ReadLine()?.Trim() ?? "";

        Console.Write("Choose protocol (1 = HTTP, 2 = HTTPS): ");
        string protocolChoice = Console.ReadLine()?.Trim();
        string protocol = protocolChoice == "2" ? "https" : "http";

        Console.Write("Enter port number (default 80 for HTTP / 443 for HTTPS): ");
        int tcpPort = int.TryParse(Console.ReadLine(), out var port)
            ? port
            : (protocol == "https" ? 443 : 80);

        Console.Write("Enter timeout in ms (default 2000): ");
        int tcpTimeout = int.TryParse(Console.ReadLine(), out var tOut) ? tOut : 2000;

        string tcpTarget = $"{protocol}://{tcpHost}:{tcpPort}";
        var (open, portTime) = await net.CheckPortOpenAsync(tcpTarget, tcpPort, tcpTimeout);
        Console.WriteLine($"Port {tcpPort} open: {open}, Time: {portTime} ms\n");

        // -------------------------
        // 2️⃣ DNS Resolve
        // -------------------------
        Console.Write("Enter hostname to resolve: ");
        string dnsHost = Console.ReadLine()?.Trim() ?? "";

        var ips = await net.DnsResolveAsync(dnsHost);
        Console.WriteLine($"Resolved IPs: {string.Join(", ", ips)}\n");

        // -------------------------
        // 3️⃣ HTTP Status
        // -------------------------
        Console.Write("Enter host for HTTP status check (e.g. secure-gateway): ");
        string urlHost = Console.ReadLine()?.Trim() ?? "";

        Console.Write("Choose protocol (1 = HTTP, 2 = HTTPS): ");
        protocolChoice = Console.ReadLine()?.Trim();
        protocol = protocolChoice == "2" ? "https" : "http";

        Console.Write("Enter port number (default 80 / 443): ");
        int urlPort = int.TryParse(Console.ReadLine(), out var uPort)
            ? uPort
            : (protocol == "https" ? 443 : 80);

        string fullUrl = $"{protocol}://{urlHost}:{urlPort}";
        Console.Write("Enter timeout in ms (default 3000): ");
        int httpTimeout = int.TryParse(Console.ReadLine(), out var hOut) ? hOut : 3000;

        var (ok, code, rtt) = await net.GetHttpStatusAsync(fullUrl, httpTimeout);
        Console.WriteLine($"HTTP OK: {ok}, Status: {code}, Time: {rtt} ms\n");

        // -------------------------
        // 4️⃣ HTTP Ping
        // -------------------------
        Console.Write("Enter host for HTTP ping (e.g. secure-gateway): ");
        string pingHost = Console.ReadLine()?.Trim() ?? "";

        Console.Write("Choose protocol (1 = HTTP, 2 = HTTPS): ");
        protocolChoice = Console.ReadLine()?.Trim();
        protocol = protocolChoice == "2" ? "https" : "http";

        Console.Write("Enter port number (default 80 / 443): ");
        int pingPort = int.TryParse(Console.ReadLine(), out var pPort)
            ? pPort
            : (protocol == "https" ? 443 : 80);

        string pingUrl = $"{protocol}://{pingHost}:{pingPort}";
        Console.Write("Enter timeout in ms (default 2000): ");
        int pingTimeout = int.TryParse(Console.ReadLine(), out var pOut) ? pOut : 2000;

        var (pingOk, pingTime) = await net.PingHostAsync(pingUrl, pingTimeout);
        Console.WriteLine($"Ping success: {pingOk}, Time: {pingTime} ms\n");

        Console.WriteLine("=== Diagnostics Complete ===");*/
    }
}
