using OutSystems.ExternalLibraries.SDK;
using System.Collections.Generic;

namespace NetDiagTools
{
    [OSInterface(
        Name = "NetDiagTools",
        Description = "Network diagnostics for OutSystems ODC — TCP, DNS, HTTP with Secure Gateway support",
        IconResourceName = "SNMTPTools.resources.netdiag.png"
    )]
    public interface INetDiagTools
    {
        [OSAction(Description = "HTTP GET the given host and report whether it succeeded plus round-trip time (ms). ErrorMessage contains the exception detail when the return value is False.")]
        bool HttpPing(
            [OSParameter(Description = "Target hostname or IP. Use 'secure-gateway' to route through the OutSystems Secure Gateway configured for this app.")]
            string Host,
            [OSParameter(Description = "TCP port. When Host is 'secure-gateway' this is the ODC-assigned tunnel port for the on-prem destination; otherwise it's the target service port (e.g. 443).")]
            int Port,
            [OSParameter(Description = "URL path to request, e.g. '/health'. Leave empty for the root path.")]
            string Path,
            [OSParameter(Description = "True to use HTTPS, False to use plain HTTP.")]
            bool UseHttps,
            [OSParameter(Description = "Optional. When tunnelling via Secure Gateway to a real HTTPS destination (e.g. Cloud Connector rule 'R:8088:google.pt:443'), set this to the real target hostname ('google.pt') so TLS SNI and cert validation match. TCP still goes to Host:Port; only the URL/SNI/Host-header use this value. Leave empty for direct calls where Host is already the real hostname.")]
            string TargetHost,
            [OSParameter(Description = "Maximum wait for the whole request, in MILLISECONDS. Typical values 1000–5000.")]
            int TimeoutMs,
            [OSParameter(Description = "Elapsed time in milliseconds. -1 when the call failed.")]
            out long ResponseTime,
            [OSParameter(Description = "Empty on success. Exception type and message chain on failure.")]
            out string ErrorMessage);

        [OSAction(Description = "Check whether a TCP port is open on the given host. ErrorMessage contains the exception detail when the return value is False.")]
        bool CheckPortOpen(
            [OSParameter(Description = "Target hostname or IP. Use 'secure-gateway' to route through the OutSystems Secure Gateway configured for this app.")]
            string Host,
            [OSParameter(Description = "TCP port to test. When Host is 'secure-gateway' this is the ODC-assigned tunnel port.")]
            int Port,
            [OSParameter(Description = "Maximum wait for the TCP handshake, in MILLISECONDS. Typical values 1000–5000. Values below ~300 ms are usually too short for real networks.")]
            int TimeoutMs,
            [OSParameter(Description = "Elapsed time in milliseconds. -1 when the call failed.")]
            out long ResponseTime,
            [OSParameter(Description = "Empty on success. Exception type and message chain on failure.")]
            out string ErrorMessage);

        [OSAction(Description = "Resolve a DNS hostname into its IP addresses. ErrorMessage is empty on success or contains the exception detail on failure.")]
        List<string> DnsResolve(
            [OSParameter(Description = "Hostname to resolve (e.g. 'example.com'). Use 'secure-gateway' to resolve the Secure Gateway host configured for this app.")]
            string Hostname,
            [OSParameter(Description = "Empty on success. Exception type and message chain on failure.")]
            out string ErrorMessage);

        [OSAction(Description = "HTTP GET the given host and return status code + response time (ms). ErrorMessage contains the exception detail when the return value is False.")]
        bool GetHttpStatus(
            [OSParameter(Description = "Target hostname or IP. Use 'secure-gateway' to route through the OutSystems Secure Gateway configured for this app.")]
            string Host,
            [OSParameter(Description = "TCP port. When Host is 'secure-gateway' this is the ODC-assigned tunnel port; otherwise it's the target service port (e.g. 443).")]
            int Port,
            [OSParameter(Description = "URL path to request, e.g. '/health'. Leave empty for the root path.")]
            string Path,
            [OSParameter(Description = "True to use HTTPS, False to use plain HTTP.")]
            bool UseHttps,
            [OSParameter(Description = "Optional. When tunnelling via Secure Gateway to a real HTTPS destination (e.g. Cloud Connector rule 'R:8088:google.pt:443'), set this to the real target hostname ('google.pt') so TLS SNI and cert validation match. TCP still goes to Host:Port; only the URL/SNI/Host-header use this value. Leave empty for direct calls where Host is already the real hostname.")]
            string TargetHost,
            [OSParameter(Description = "Maximum wait for the whole request, in MILLISECONDS. Typical values 1000–5000.")]
            int TimeoutMs,
            [OSParameter(Description = "HTTP status code returned by the server (e.g. 200). -1 when the call failed before receiving a response.")]
            out int StatusCode,
            [OSParameter(Description = "Elapsed time in milliseconds. -1 when the call failed.")]
            out long ResponseTime,
            [OSParameter(Description = "Empty on success. Exception type and message chain on failure.")]
            out string ErrorMessage);
    }
}
