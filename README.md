# 🌐 NetDiagTools

**NetDiagTools** (formerly SNMPTools) is a C# external logic library for **OutSystems ODC** providing a suite of **network diagnostic tools** — TCP port checks, DNS resolution, HTTP reachability, and HTTP status inspection — with first-class support for the OutSystems **Secure Gateway (Cloud Connector) chisel tunnels**.

Repository name (`SNMTPTools`) is legacy; the assembly, OSInterface, namespace, and consumer-facing types are all `NetDiagTools`.

---

## 🚀 Actions exposed to OutSystems

| Action | What it does |
|---|---|
| `CheckPortOpen` | Opens a raw TCP connection to `Host:Port` and reports success + latency |
| `DnsResolve` | Resolves a hostname to its IP addresses |
| `HttpPing` | HTTP GET the target and report success + round-trip time |
| `GetHttpStatus` | HTTP GET the target and return HTTP status code + response time |

Every action also returns an **`ErrorMessage`** output — empty on success, exception type + inner-exception chain on failure — so you can diagnose from the low-code side without touching container logs.

---

## 🔒 Secure Gateway support

Pass `Host = "secure-gateway"` and the library resolves the hostname from the `SECURE_GATEWAY` environment variable that ODC injects at runtime. `Port` is always supplied by the caller — with Secure Gateway it's the ODC-assigned tunnel port for the destination (the "left side" of the Cloud Connector rule).

### SNI / certificate override for HTTPS tunnels

For rules that forward to a real HTTPS destination (e.g. `R:8088:google.pt:443`), a raw HTTPS call to the gateway host fails because the server's certificate is issued for the real target (`google.pt`), not the gateway. Set the **`TargetHost`** input to the real destination hostname; the library then:

- Builds the URL with `TargetHost` (so TLS SNI, cert validation, and the `Host:` header all match the target)
- Overrides the TCP socket via `SocketsHttpHandler.ConnectCallback` so bytes still traverse the gateway on `Host:Port`

Leave `TargetHost` empty for direct calls or gateway tunnels to plain HTTP services.

---

## 🛠️ Requirements
- .NET 10 SDK
- OutSystems Developer Cloud (ODC) with External Logic enabled
- `OutSystems.ExternalLibraries.SDK` 1.5.0

---

## 📦 Building and publishing

Local build:

```powershell
dotnet build -c Release
```

Publish the DLL to upload to ODC:

```powershell
dotnet publish -c Release
# Output: bin\Release\net10.0\publish\NetDiagTools.dll  (assembly filename remains SNMTPTools.dll for backwards compatibility)
```

Upload the resulting DLL through the ODC portal's External Logic UI, then rebind the actions in your consumer app.

---

## 🧭 Typical usage patterns

**Test on-prem service via Secure Gateway (plain HTTP or same-name HTTPS):**
```
CheckPortOpen(Host="secure-gateway", Port=<tunnel-port>, TimeoutMs=5000)
```

**Test on-prem HTTPS service exposing a mismatched cert (or public HTTPS via tunnel):**
```
GetHttpStatus(
    Host="secure-gateway",
    Port=8088,
    Path="/health",
    UseHttps=true,
    TargetHost="my-onprem-api.company.local",   // or "google.pt", etc.
    TimeoutMs=5000)
```

**Direct call (no gateway):**
```
GetHttpStatus(
    Host="api.example.com",
    Port=443,
    Path="/status",
    UseHttps=true,
    TargetHost="",              // leave empty for direct
    TimeoutMs=5000)
```

---

## 🔁 Changelog — 2026-07-06

- **Target framework** bumped to **.NET 10**.
- **Renamed** to `NetDiagTools` (OSInterface, namespace, class, interface). Old names `SNMPTools` / `iSNMPTools` removed.
- **Project type** changed from executable to library (`OutputType=Exe` removed); dropped the unused `Program.cs` scaffold.
- **Secure Gateway resolver rewritten** to be host-only. The prior implementation mixed the env-var value into URLs verbatim, producing malformed strings like `http://https://…` and passing URLs to `TcpClient.ConnectAsync`.
- **`TcpClient.ConnectAsync`** now uses the cancellation-token overload — no orphaned tasks on timeout.
- **`HttpClient`** now uses `SocketsHttpHandler` with `PooledConnectionLifetime = 5min` so DNS changes on the gateway host are picked up. `HttpResponseMessage` is properly disposed.
- **New parameters** on HTTP actions: `Path`, `UseHttps`, `TargetHost`.
- **Renamed** `Timeout` → `TimeoutMs` everywhere so the unit is unambiguous.
- **New output**: `ErrorMessage` on every action, containing exception type + inner-exception chain for low-code diagnosis.
- **`[OSParameter]`** descriptions added to every input and output — descriptions now appear in the ODC low-code inspector.
- **New icon**: radar/signal design (`resources/netdiag.png`), wired via `IconResourceName`.
- **Fixed**: `DnsResolve` no longer receives URLs (would throw); `CheckPortOpen` no longer receives URLs (would throw when the env var contained a scheme).

Consumers must rebind actions in ODC after upgrading — several signatures changed.

---

## ⚖️ License
GNU General Public License v3.0 (GPLv3). See [LICENSE](./LICENSE).

---

## 📬 Contact
📧 cristiano.costa@outsystems.com
