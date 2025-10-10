using OutSystems.ExternalLibraries.SDK;
using System.Collections.Generic;

namespace SNMPTools
{
    /// <summary>
    /// SNMPTools interface exposes network diagnostic tools for OutSystems integrations.
    /// </summary>
    [OSInterface(Name = "SNMPTools", Description = "SNMP and network diagnostic tools for reachability, DNS, HTTP, TCP and route tracing"/* IconResourceName = "SNMPTools.resources.snmp.png"*/)]
    public interface iSNMPTools
    {
        [OSAction(Description = "Ping a host or URL using HTTP and return round-trip time")]
        bool PingHost(string IP, int Timeout, out long ResponseTime);

        [OSAction(Description = "Check if a TCP port is open on the given host")]
        bool CheckPortOpen(string Host, int Port, int Timeout, out long ResponseTime);

        [OSAction(Description = "Resolve a DNS hostname into its IP addresses")]
        List<string> DnsResolve(string Hostname);

        [OSAction(Description = "Get the HTTP status code and response time for a URL")]
        bool GetHttpStatus(string Url, int Timeout, out int StatusCode, out long ResponseTime);

        [OSAction(Description = "Perform a traceroute to the destination host")]
        List<string> Traceroute(string Host, int MaxHops, int Timeout);
    }
}
