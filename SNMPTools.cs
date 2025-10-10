using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using SNMPTools;

namespace SNMPTools
{
    /// <summary>
    /// Implementation of SNMPTools for OutSystems.
    /// Wraps NetworkTools async methods for synchronous OutSystems actions.
    /// </summary>
    public class SNMPTools : iSNMPTools
    {
        private readonly NetworkTools _tools = new NetworkTools();

        public bool PingHost(string IP, int Timeout, out long ResponseTime)
        {
            var result = _tools.PingHostAsync(IP, Timeout).Result;
            ResponseTime = result.Success ? result.ResponseTime : -1;
            return result.Success;
        }

        public bool CheckPortOpen(string Host, int Port, int Timeout, out long ResponseTime)
        {
            var result = _tools.CheckPortOpenAsync(Host, Port, Timeout).Result;
            ResponseTime = result.IsOpen ? result.ResponseTime : -1;
            return result.IsOpen;
        }

        public List<string> DnsResolve(string Hostname)
        {
            return _tools.DnsResolveAsync(Hostname).Result;
        }

        public bool GetHttpStatus(string Url, int Timeout, out int StatusCode, out long ResponseTime)
        {
            var result = _tools.GetHttpStatusAsync(Url, Timeout).Result;
            StatusCode = result.StatusCode;
            ResponseTime = result.ResponseTime;
            return result.Success;
        }

        public List<string> Traceroute(string Host, int MaxHops, int Timeout)
        {
            return _tools.TracerouteAsync(Host, MaxHops, Timeout).Result;
        }
    }

    /// <summary>
    /// Helper class containing all async network methods.
    /// </summary>
    public class NetworkTools
    {
        private static readonly HttpClient _httpClient = new HttpClient();

        // TCP Port Check
        public async Task<(bool IsOpen, long ResponseTime)> CheckPortOpenAsync(string host, int port, int timeoutMs)
        {
            var stopwatch = Stopwatch.StartNew();
            try
            {
                using var tcpClient = new TcpClient();
                var connectTask = tcpClient.ConnectAsync(host, port);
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

        // DNS Resolve
        public async Task<List<string>> DnsResolveAsync(string hostname)
        {
            var result = new List<string>();
            try
            {
                var addresses = await Dns.GetHostAddressesAsync(hostname);
                foreach (var addr in addresses)
                    result.Add(addr.ToString());
            }
            catch { }
            return result;
        }

        // HTTP Ping
        public async Task<(bool Success, long ResponseTime)> PingHostAsync(string IP, int Timeout)
        {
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

        // HTTP Status
        public async Task<(bool Success, int StatusCode, long ResponseTime)> GetHttpStatusAsync(string url, int Timeout)
        {
            try
            {
                if (!url.StartsWith("http://") && !url.StartsWith("https://"))
                    url = "http://" + url;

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

        // Traceroute
        public async Task<List<string>> TracerouteAsync(string host, int maxHops = 30, int timeoutMs = 3000)
        {
            var hops = new List<string>();
            try
            {
                IPAddress destination = null;
                IPAddress[] addresses = await Dns.GetHostAddressesAsync(host);

                foreach (var addr in addresses)
                    if (addr.AddressFamily == AddressFamily.InterNetwork)
                    {
                        destination = addr;
                        break;
                    }

                if (destination == null && addresses.Length > 0)
                    destination = addresses[0];

                if (destination == null)
                {
                    hops.Add("Error: Could not resolve host to any IP.");
                    return hops;
                }

                using var udpClient = new UdpClient(destination.AddressFamily);
                using var icmpReceiver = new UdpClient(destination.AddressFamily);

                var listenPort = 33434;
                var buffer = new byte[32];
                new Random().NextBytes(buffer);

                for (int ttl = 1; ttl <= maxHops; ttl++)
                {
                    try
                    {
                        udpClient.Client.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.IpTimeToLive, ttl);
                        udpClient.Client.SendTimeout = timeoutMs;

                        var stopwatch = Stopwatch.StartNew();
                        await udpClient.SendAsync(buffer, buffer.Length, new IPEndPoint(destination, listenPort));

                        var receiveTask = icmpReceiver.ReceiveAsync();
                        var completed = await Task.WhenAny(receiveTask, Task.Delay(timeoutMs));
                        stopwatch.Stop();

                        if (completed == receiveTask)
                        {
                            var remote = receiveTask.Result.RemoteEndPoint.Address.ToString();
                            hops.Add($"{ttl}\t{remote}\t{stopwatch.ElapsedMilliseconds} ms");

                            if (remote == destination.ToString())
                                break;
                        }
                        else
                        {
                            hops.Add($"{ttl}\t*\tTimeout");
                        }
                    }
                    catch
                    {
                        hops.Add($"{ttl}\tError or blocked");
                    }
                }
            }
            catch (Exception ex)
            {
                hops.Add($"Error: {ex.Message}");
            }

            return hops;
        }
    }
}
