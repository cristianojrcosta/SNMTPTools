using OutSystems.ExternalLibraries.SDK;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace SNMPTools
{
    /// <summary>
    /// Implementation of SNMPTools for OutSystems with Secure Gateway support.
    /// </summary>
    public class SNMPTools : iSNMPTools
    {
        private static readonly HttpClient _httpClient = new HttpClient();

        // 🔒 Secure Gateway resolver (handles ports and adds HTTPS)
        public static string ResolveSecureGateway(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return input;

            bool hasHttpsPrefix = input.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
            bool hasHttpPrefix = input.StartsWith("http://", StringComparison.OrdinalIgnoreCase);

            // If user typed secure-gateway (optionally with port)
            if (input.Contains("secure-gateway", StringComparison.OrdinalIgnoreCase))
            {
                string secureGatewayBaseURL = Environment.GetEnvironmentVariable("SECURE_GATEWAY");

                // Step 1. Prefer the ENV var if provided
                if (!string.IsNullOrWhiteSpace(secureGatewayBaseURL))
                {
                    secureGatewayBaseURL = secureGatewayBaseURL.TrimEnd('/');

                    // Preserve custom port if provided (e.g., secure-gateway:8090)
                    string finalUrl;
                    int portIndex = input.LastIndexOf(':');
                    if (portIndex > 0 && portIndex < input.Length - 1 &&
                        int.TryParse(input.Substring(portIndex + 1), out int port))
                    {
                        finalUrl = $"{secureGatewayBaseURL}:{port}";
                    }
                    else
                    {
                        finalUrl = secureGatewayBaseURL;
                    }

                    // Always enforce https:// prefix unless user provided otherwise
                    if (!finalUrl.StartsWith("http://") && !finalUrl.StartsWith("https://"))
                        finalUrl = "https://" + finalUrl;

                    return finalUrl;
                }

                // Step 2. No ENV var: fallback to local HTTPS form
                if (!hasHttpPrefix && !hasHttpsPrefix)
                {
                    // If user includes port (e.g., secure-gateway:8090), keep it
                    return "https://" + input;
                }
            }

            // Default: return as-is
            return input;
        }

        // --- Internal Async Methods ------------------------------------------------------

        private async Task<(bool IsOpen, long ResponseTime)> CheckPortOpenAsync(string host, int port, int timeoutMs)
        {
            host = ResolveSecureGateway(host);
            var stopwatch = Stopwatch.StartNew();

            try
            {
                using var tcpClient = new TcpClient();
                string targetHost = host;

                // handle URLs (http:// or https://)
                if (Uri.TryCreate(host, UriKind.Absolute, out var uri))
                    targetHost = uri.Host;

                var connectTask = tcpClient.ConnectAsync(targetHost, port);
                var completed = await Task.WhenAny(connectTask, Task.Delay(timeoutMs));
                stopwatch.Stop();

                if (completed == connectTask && tcpClient.Connected)
                    return (true, stopwatch.ElapsedMilliseconds);

                return (false, -1);
            }
            catch
            {
                stopwatch.Stop();
                return (false, -1);
            }
        }

        private async Task<List<string>> DnsResolveAsync(string hostname)
        {
            hostname = ResolveSecureGateway(hostname);
            var result = new List<string>();
            try
            {
                string hostToResolve = hostname.Replace("https://", "").Replace("http://", "");
                var addresses = await Dns.GetHostAddressesAsync(hostToResolve);
                foreach (var addr in addresses)
                    result.Add(addr.ToString());
            }
            catch
            {
                result.Add("DNS resolution failed");
            }
            return result;
        }

        private async Task<(bool Success, long ResponseTime)> PingHostAsync(string IP, int Timeout)
        {
            IP = ResolveSecureGateway(IP);
            try
            {
                if (!IP.StartsWith("http://") && !IP.StartsWith("https://"))
                    IP = "http://" + IP;

                using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(Timeout));
                var stopwatch = Stopwatch.StartNew();
                var response = await _httpClient.GetAsync(IP, cts.Token);
                stopwatch.Stop();

                return (response.IsSuccessStatusCode, stopwatch.ElapsedMilliseconds);
            }
            catch
            {
                return (false, -1);
            }
        }

        private async Task<(bool Success, int StatusCode, long ResponseTime)> GetHttpStatusAsync(string url, int Timeout)
        {
            url = ResolveSecureGateway(url);
            try
            {
                if (!url.StartsWith("http://") && !url.StartsWith("https://"))
                    url = "https://" + url; // default to https for secure-gateway

                using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(Timeout));
                var stopwatch = Stopwatch.StartNew();
                var response = await _httpClient.GetAsync(url, cts.Token);
                stopwatch.Stop();

                return (response.IsSuccessStatusCode, (int)response.StatusCode, stopwatch.ElapsedMilliseconds);
            }
            catch
            {
                return (false, -1, -1);
            }
        }

        // --- OutSystems-exposed Sync Wrappers --------------------------------------------

        public bool PingHost(string IP, int Timeout, out long ResponseTime)
        {
            var result = PingHostAsync(IP, Timeout).Result;
            ResponseTime = result.ResponseTime;
            return result.Success;
        }

        public bool CheckPortOpen(string Host, int Port, int Timeout, out long ResponseTime)
        {
            var result = CheckPortOpenAsync(Host, Port, Timeout).Result;
            ResponseTime = result.ResponseTime;
            return result.IsOpen;
        }

        public List<string> DnsResolve(string Hostname)
        {
            return DnsResolveAsync(Hostname).Result;
        }

        public bool GetHttpStatus(string Url, int Timeout, out int StatusCode, out long ResponseTime)
        {
            var result = GetHttpStatusAsync(Url, Timeout).Result;
            StatusCode = result.StatusCode;
            ResponseTime = result.ResponseTime;
            return result.Success;
        }
    }
}
