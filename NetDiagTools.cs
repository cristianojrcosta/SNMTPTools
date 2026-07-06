using OutSystems.ExternalLibraries.SDK;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace NetDiagTools
{
    /// <summary>
    /// Network diagnostic tools for OutSystems ODC with Secure Gateway (chisel tunnel) support.
    /// When Host is "secure-gateway" the hostname is resolved from the SECURE_GATEWAY env var.
    /// For HTTP actions, TargetHost lets callers set the real destination for SNI / cert
    /// validation while the TCP socket still goes to the gateway — essential when tunnelling
    /// to real HTTPS endpoints whose certificates don't match the gateway host.
    /// </summary>
    public class NetDiagTools : INetDiagTools
    {
        // Shared client for direct (non-redirected) calls. Rotates pooled connections every 5 min.
        private static readonly HttpClient _httpClient = new HttpClient(new SocketsHttpHandler
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5)
        });

        /// <summary>
        /// If <paramref name="host"/> is the literal "secure-gateway", replace it with the
        /// hostname from the SECURE_GATEWAY env var. Scheme/port on the env var are stripped.
        /// </summary>
        public static string ResolveHost(string host)
        {
            if (string.IsNullOrWhiteSpace(host))
                return host;

            if (!host.Equals("secure-gateway", StringComparison.OrdinalIgnoreCase))
                return host;

            string? envValue = Environment.GetEnvironmentVariable("SECURE_GATEWAY");
            if (string.IsNullOrWhiteSpace(envValue))
                return host;

            if (Uri.TryCreate(envValue, UriKind.Absolute, out var uri))
                return uri.Host;

            int colonIdx = envValue.IndexOf(':');
            return colonIdx > 0 ? envValue.Substring(0, colonIdx) : envValue;
        }

        private static string BuildUrl(string host, int port, string path, bool useHttps)
        {
            string scheme = useHttps ? "https" : "http";
            string normalizedPath = string.IsNullOrEmpty(path)
                ? ""
                : (path.StartsWith("/") ? path : "/" + path);
            return $"{scheme}://{host}:{port}{normalizedPath}";
        }

        private static string DescribeError(Exception ex)
        {
            var messages = new List<string> { $"{ex.GetType().Name}: {ex.Message}" };
            var inner = ex.InnerException;
            while (inner != null)
            {
                messages.Add($"{inner.GetType().Name}: {inner.Message}");
                inner = inner.InnerException;
            }
            return string.Join(" | ", messages);
        }

        /// <summary>
        /// Builds an HttpClient whose TCP connection always goes to (tcpHost, tcpPort)
        /// regardless of what host the request URL names. The URL's host is still used for
        /// TLS SNI and certificate validation.
        /// </summary>
        private static HttpClient CreateRedirectedClient(string tcpHost, int tcpPort)
        {
            var handler = new SocketsHttpHandler
            {
                ConnectCallback = async (ctx, ct) =>
                {
                    var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                    try
                    {
                        await socket.ConnectAsync(tcpHost, tcpPort, ct);
                        return new NetworkStream(socket, ownsSocket: true);
                    }
                    catch
                    {
                        socket.Dispose();
                        throw;
                    }
                }
            };
            return new HttpClient(handler);
        }

        // --- Core async operations -------------------------------------------------

        private async Task<(bool IsOpen, long ResponseTime, string ErrorMessage)> CheckPortOpenAsync(string host, int port, int timeoutMs)
        {
            host = ResolveHost(host);
            var stopwatch = Stopwatch.StartNew();

            try
            {
                using var cts = new CancellationTokenSource(timeoutMs);
                using var tcpClient = new TcpClient();
                Console.WriteLine($"[CheckPortOpen] Connecting to {host}:{port}");
                await tcpClient.ConnectAsync(host, port, cts.Token);
                stopwatch.Stop();
                Console.WriteLine($"[CheckPortOpen] Connected in {stopwatch.ElapsedMilliseconds} ms");
                return (tcpClient.Connected, stopwatch.ElapsedMilliseconds, string.Empty);
            }
            catch (OperationCanceledException)
            {
                stopwatch.Stop();
                string msg = $"Timed out after {timeoutMs} ms";
                Console.WriteLine($"[CheckPortOpen] {host}:{port} {msg}");
                return (false, -1, msg);
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                string msg = DescribeError(ex);
                Console.WriteLine($"[CheckPortOpen] {host}:{port} failed - {msg}");
                return (false, -1, msg);
            }
        }

        private async Task<(List<string> Addresses, string ErrorMessage)> DnsResolveAsync(string hostname)
        {
            hostname = ResolveHost(hostname);
            var result = new List<string>();

            try
            {
                var addresses = await Dns.GetHostAddressesAsync(hostname);
                foreach (var addr in addresses)
                    result.Add(addr.ToString());
                return (result, string.Empty);
            }
            catch (Exception ex)
            {
                string msg = DescribeError(ex);
                Console.WriteLine($"[DnsResolve] {hostname} failed - {msg}");
                return (result, msg);
            }
        }

        private async Task<(bool Success, long ResponseTime, string ErrorMessage)> HttpPingAsync(
            string host, int port, string path, bool useHttps, string targetHost, int timeoutMs)
        {
            string tcpHost = ResolveHost(host);
            bool useRedirect = !string.IsNullOrWhiteSpace(targetHost)
                               && !string.Equals(targetHost, tcpHost, StringComparison.OrdinalIgnoreCase);
            string urlHost = useRedirect ? targetHost : tcpHost;
            string url = BuildUrl(urlHost, port, path, useHttps);

            HttpClient client = useRedirect ? CreateRedirectedClient(tcpHost, port) : _httpClient;

            try
            {
                using var cts = new CancellationTokenSource(timeoutMs);
                var stopwatch = Stopwatch.StartNew();
                using var response = await client.GetAsync(url, cts.Token);
                stopwatch.Stop();
                Console.WriteLine($"[HttpPing] {url} (tcp={tcpHost}:{port}) -> {(int)response.StatusCode} in {stopwatch.ElapsedMilliseconds} ms");
                return (response.IsSuccessStatusCode, stopwatch.ElapsedMilliseconds, string.Empty);
            }
            catch (Exception ex)
            {
                string msg = DescribeError(ex);
                Console.WriteLine($"[HttpPing] {url} (tcp={tcpHost}:{port}) failed - {msg}");
                return (false, -1, msg);
            }
            finally
            {
                if (useRedirect) client.Dispose();
            }
        }

        private async Task<(bool Success, int StatusCode, long ResponseTime, string ErrorMessage)> GetHttpStatusAsync(
            string host, int port, string path, bool useHttps, string targetHost, int timeoutMs)
        {
            string tcpHost = ResolveHost(host);
            bool useRedirect = !string.IsNullOrWhiteSpace(targetHost)
                               && !string.Equals(targetHost, tcpHost, StringComparison.OrdinalIgnoreCase);
            string urlHost = useRedirect ? targetHost : tcpHost;
            string url = BuildUrl(urlHost, port, path, useHttps);

            HttpClient client = useRedirect ? CreateRedirectedClient(tcpHost, port) : _httpClient;

            try
            {
                using var cts = new CancellationTokenSource(timeoutMs);
                var stopwatch = Stopwatch.StartNew();
                using var response = await client.GetAsync(url, cts.Token);
                stopwatch.Stop();
                Console.WriteLine($"[GetHttpStatus] {url} (tcp={tcpHost}:{port}) -> {(int)response.StatusCode} in {stopwatch.ElapsedMilliseconds} ms");
                return (response.IsSuccessStatusCode, (int)response.StatusCode, stopwatch.ElapsedMilliseconds, string.Empty);
            }
            catch (Exception ex)
            {
                string msg = DescribeError(ex);
                Console.WriteLine($"[GetHttpStatus] {url} (tcp={tcpHost}:{port}) failed - {msg}");
                return (false, -1, -1, msg);
            }
            finally
            {
                if (useRedirect) client.Dispose();
            }
        }

        // --- OutSystems-exposed synchronous wrappers -------------------------------

        public bool CheckPortOpen(string Host, int Port, int TimeoutMs, out long ResponseTime, out string ErrorMessage)
        {
            var result = CheckPortOpenAsync(Host, Port, TimeoutMs).GetAwaiter().GetResult();
            ResponseTime = result.ResponseTime;
            ErrorMessage = result.ErrorMessage;
            return result.IsOpen;
        }

        public List<string> DnsResolve(string Hostname, out string ErrorMessage)
        {
            var result = DnsResolveAsync(Hostname).GetAwaiter().GetResult();
            ErrorMessage = result.ErrorMessage;
            return result.Addresses;
        }

        public bool HttpPing(string Host, int Port, string Path, bool UseHttps, string TargetHost, int TimeoutMs, out long ResponseTime, out string ErrorMessage)
        {
            var result = HttpPingAsync(Host, Port, Path, UseHttps, TargetHost, TimeoutMs).GetAwaiter().GetResult();
            ResponseTime = result.ResponseTime;
            ErrorMessage = result.ErrorMessage;
            return result.Success;
        }

        public bool GetHttpStatus(string Host, int Port, string Path, bool UseHttps, string TargetHost, int TimeoutMs, out int StatusCode, out long ResponseTime, out string ErrorMessage)
        {
            var result = GetHttpStatusAsync(Host, Port, Path, UseHttps, TargetHost, TimeoutMs).GetAwaiter().GetResult();
            StatusCode = result.StatusCode;
            ResponseTime = result.ResponseTime;
            ErrorMessage = result.ErrorMessage;
            return result.Success;
        }
    }
}
