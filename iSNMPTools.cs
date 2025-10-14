using OutSystems.ExternalLibraries.SDK;
using System.Collections.Generic;

namespace SNMPTools
{
    [OSInterface(
        Name = "SNMPTools",
        Description = "Network diagnostic tools for reachability, DNS, HTTP, and TCP"
    )]
    public interface iSNMPTools
    {
        [OSAction(Description = "Ping a host or URL using HTTP and return round-trip time (ms)")]
        bool PingHost(string IP, int Timeout, out long ResponseTime);

        [OSAction(Description = "Check if a TCP port is open on the given host")]
        bool CheckPortOpen(string Host, int Port, int Timeout, out long ResponseTime);

        [OSAction(Description = "Resolve a DNS hostname into its IP addresses")]
        List<string> DnsResolve(string Hostname);

        [OSAction(Description = "Get the HTTP status code and response time for a URL")]
        bool GetHttpStatus(string Url, int Timeout, out int StatusCode, out long ResponseTime);
    }
}
