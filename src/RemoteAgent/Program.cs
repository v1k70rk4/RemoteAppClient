using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RemoteAgent.Commands;
using RemoteAgent.Configuration;
using RemoteAgent.Enrollment;
using RemoteAgent.Services;
using RemoteAgent.Telemetry;
using RemoteAgent.Tunnel;

RemoteAgent.Globalization.RuntimeLanguage.ApplyFromSharedSettings();

// "enroll" mode: install-time interactive step; enrolls the device instead of starting the service.
if (args is ["enroll", ..])
    return await EnrollCommand.RunAsync(args[1..]);

// "provision-vnc" mode: silent TightVNC install and hardening; requires admin/SYSTEM.
if (args is ["provision-vnc", ..])
    return await RemoteAgent.Vnc.VncProvisioner.RunAsync(args[1..]);

// Local VNC lock (admin/SYSTEM): disables or enables remote access on this device.
if (args is ["vnc-lock", ..]) return RemoteAgent.Vnc.VncLock.Lock();
if (args is ["vnc-unlock", ..]) return RemoteAgent.Vnc.VncLock.Unlock();

// Local file-transfer lock (admin/SYSTEM): disables or enables file transfer on this device, independent of VNC.
if (args is ["file-lock", ..]) return RemoteAgent.Files.FileLock.Lock();
if (args is ["file-unlock", ..]) return RemoteAgent.Files.FileLock.Unlock();

// "remove-vnc" mode: force-remove TightVNC (service + files + registry). Used by the MSI uninstall.
if (args is ["remove-vnc", ..]) return RemoteAgent.Vnc.VncProvisioner.Remove();

// Service install/uninstall (admin). Optional: --owner "<name>" --group "<group>".
// Display name becomes "{owner} RemoteAppClient Agent ({group})".
if (args is ["install-service", ..])
    return await RemoteAgent.ServiceControl.InstallAsync(ArgVal(args, "--owner"), ArgVal(args, "--group"));
if (args is ["uninstall-service", ..]) return await RemoteAgent.ServiceControl.UninstallAsync();

static string? ArgVal(string[] a, string flag)
{
    var i = Array.IndexOf(a, flag);
    return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
}

// The wss443 transport tunnels SSH over a WebSocket at the server's /ssh path, which mirrors the
// C2 URL (…/agent → …/ssh). Empty when no C2 URL is configured.
static string DeriveSshUrl(string c2Url)
{
    if (string.IsNullOrWhiteSpace(c2Url)) return "";
    try { return new UriBuilder(new Uri(c2Url)) { Path = "/ssh" }.Uri.ToString(); }
    catch { return c2Url.Replace("/agent", "/ssh"); }
}

// "bootstrap <blob>" mode: prepares tokenless self-install by writing bootstrap.dat.
if (args is ["bootstrap", var bootstrapBlob, ..])
{
    RemoteAgent.Security.DataDirectorySecurity.Secure(@"C:\ProgramData\RemoteAgent");
    var written = RemoteAgent.Enrollment.BootstrapEnroller.WriteBootstrapFile(bootstrapBlob, @"C:\ProgramData\RemoteAgent");
    RemoteAgent.Security.DataDirectorySecurity.ClaimForAdministrators(@"C:\ProgramData\RemoteAgent\bootstrap.dat");
    return written;
}

var builder = Host.CreateApplicationBuilder(args);

// Runs as a Windows service under SYSTEM. It can also run from console for debugging.
builder.Services.AddWindowsService(o => o.ServiceName = "RemoteAgent");

// A background-service failure should not stop the whole agent, for example while the
// certificate is missing before enrollment; services handle and retry their own failures.
builder.Services.Configure<HostOptions>(o =>
    o.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.Ignore);

// Logging: console plus Windows EventLog, which is the visible log for the SYSTEM service, plus a daily file
// under ProgramData that an operator can download whole. diag.json next to the enrollment is watched: the
// "diag" command writes it to raise the live log level for a few hours, and deletes it to lower it again - no
// restart either way. Only its expiry is read; the levels are fixed in code (see Diagnostics.DiagMode).
var dataDir = builder.Configuration["Agent:EnrollmentDir"] is { Length: > 0 } configuredDir ? configuredDir : @"C:\ProgramData\RemoteAgent";
RemoteAgent.Diagnostics.DiagMode.Configure(dataDir);
// Both folders are secured before anything in them is read: SYSTEM and Administrators only, and whatever
// someone else put inside is removed (see Security.DataDirectorySecurity). A console run without rights
// simply gets a failed result, logged once the host is up.
// TightVNC's old log folder only while the installed TightVNC still logs there: from 2.8.91 it keeps (and secures)
// its own, and its installer removes the old folder, which the agent would otherwise make again at every start.
var securedFolders = (RemoteAgent.Vnc.VncProvisioner.InstalledKeepsOwnLog
        ? new[] { dataDir }
        : new[] { dataDir, RemoteAgent.Security.DataDirectorySecurity.TightVncDataDirectory })
    .Select(d => (Folder: d, Result: RemoteAgent.Security.DataDirectorySecurity.Secure(d)))
    .ToArray();
((IConfigurationBuilder)builder.Configuration).Add(new RemoteAgent.Diagnostics.DiagConfigurationSource());
builder.Logging.AddEventLog(o => o.SourceName = "RemoteAgent");
builder.Logging.Services.AddSingleton(new RemoteAgent.Diagnostics.FileLogProvider(RemoteAgent.Diagnostics.DiagMode.LogDirectory, retentionDays: 14));
builder.Logging.Services.AddSingleton<ILoggerProvider>(sp => sp.GetRequiredService<RemoteAgent.Diagnostics.FileLogProvider>());

// Bind configuration.
builder.Services.Configure<AgentOptions>(
    builder.Configuration.GetSection(AgentOptions.SectionName));

// Enrollment binding: when enrollment.json exists, it supplies server URLs and the
// client-cert PFX, overriding appsettings placeholders. This defines where and with
// which identity an enrolled device connects.
builder.Services.PostConfigure<AgentOptions>(opt =>
{
    var path = Path.Combine(opt.EnrollmentDir, "enrollment.json");
    if (!File.Exists(path)) return;

    EnrollmentRecord? rec;
    try { rec = JsonSerializer.Deserialize(File.ReadAllText(path), AgentLocalJsonContext.Default.EnrollmentRecord); }
    catch { return; }
    if (rec is null || string.IsNullOrWhiteSpace(rec.ServerUrl)) return;
    // A plain-HTTP server anywhere but this machine is not connected to; the host logs it once it is up.
    if (!RemoteAgent.Admin.ServerUrlPolicy.IsAllowed(rec.ServerUrl)) { opt.InsecureServerUrl = rec.ServerUrl; return; }

    if (!string.IsNullOrWhiteSpace(rec.DeviceId)) opt.AgentId = rec.DeviceId; // server-side DeviceId (cert CN)
    var baseUrl = rec.ServerUrl.TrimEnd('/');
    opt.CommandChannel.Url = baseUrl.Replace("https://", "wss://").Replace("http://", "ws://") + "/agent";
    opt.Telemetry.IngestUrl = baseUrl + "/api/telemetry";
    var provider = rec.KeyProvider ?? RemoteAgent.Security.DeviceKeyStore.File;
    if (provider is RemoteAgent.Security.DeviceKeyStore.Tpm or RemoteAgent.Security.DeviceKeyStore.Software)
    {
        // Key and certificate in LocalMachine\My: the services load by thumbprint, no file.
        opt.ClientCertPfxPath = "";
        opt.CommandChannel.ClientCertThumbprint = rec.CertThumbprint;
        opt.Telemetry.ClientCertThumbprint = rec.CertThumbprint;
    }
    else
        opt.ClientCertPfxPath = Path.Combine(opt.EnrollmentDir, "agent.pfx.dat");
    var pfxOrNull = string.IsNullOrEmpty(opt.ClientCertPfxPath) ? null : opt.ClientCertPfxPath;
    RemoteAgent.Security.DeviceIdentity.Set(new RemoteAgent.Security.DeviceIdentity.Snapshot(
        provider, rec.CertThumbprint, rec.KeyName, pfxOrNull,
        rec.CertNotAfterUtc ?? RemoteAgent.Security.DeviceIdentity.ReadNotAfter(pfxOrNull, rec.CertThumbprint)));
    if (!string.IsNullOrWhiteSpace(rec.CommandSigningPublicKey))
        opt.CommandChannel.CommandSigningPublicKey = rec.CommandSigningPublicKey;

    // Bastion tunnel config from enrollment.
    if (!string.IsNullOrWhiteSpace(rec.BastionHost))
    {
        opt.Tunnel.BastionHost = rec.BastionHost;
        opt.Tunnel.BastionPort = rec.BastionPort;
        opt.Tunnel.BastionUser = rec.BastionUser;
        opt.Tunnel.BastionHostKey = rec.BastionHostKey;
        opt.Tunnel.PrivateKeyPath = Path.Combine(opt.EnrollmentDir, "id_ed25519");
        opt.Tunnel.CertificatePath = Path.Combine(opt.EnrollmentDir, "id_ed25519-cert.pub");
        var sshProvider = rec.SshKeyProvider ?? RemoteAgent.Security.DeviceKeyStore.File;
        RemoteAgent.Security.SshIdentity.Set(sshProvider is RemoteAgent.Security.DeviceKeyStore.Tpm or RemoteAgent.Security.DeviceKeyStore.Software
            ? new RemoteAgent.Security.SshIdentity.Snapshot(sshProvider, rec.SshKeyName,
                Path.Combine(opt.EnrollmentDir, RemoteAgent.Security.SshKeyStore.PublicKeyFile),
                Path.Combine(opt.EnrollmentDir, RemoteAgent.Security.SshKeyStore.CertificateFile), null)
            : new RemoteAgent.Security.SshIdentity.Snapshot(RemoteAgent.Security.DeviceKeyStore.File, null,
                opt.Tunnel.PrivateKeyPath + ".pub", opt.Tunnel.CertificatePath, opt.Tunnel.PrivateKeyPath));
    }
});

// Shared state and infrastructure.
builder.Services.AddSingleton<CommandBus>();
builder.Services.AddSingleton<TunnelState>();
builder.Services.AddSingleton<TransportState>(sp =>
{
    var o = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AgentOptions>>().Value;
    return new TransportState(o.Tunnel.BastionTransport, DeriveSshUrl(o.CommandChannel.Url),
        o.ClientCertPfxPath, o.CommandChannel.ClientCertThumbprint, o.CommandChannel.ServerCertPinSha256);
});
builder.Services.AddSingleton<AgentStatusState>();
builder.Services.AddSingleton<AgentUplink>();
builder.Services.AddSingleton<ReconnectSignal>();
builder.Services.AddSingleton<RemoteAgent.Power.SessionKeepAwake>();
builder.Services.AddSingleton<CommandVerifier>();
builder.Services.AddSingleton<SystemInfoCollector>();
builder.Services.AddSingleton<RemoteAgent.Update.UpdateInstaller>();

// Background services.
builder.Services.AddSingleton<RemoteAgent.Time.TimeSyncTrigger>();
builder.Services.AddHostedService<TimeSyncService>();
builder.Services.AddHostedService<CommandChannelService>();
builder.Services.AddHostedService<TunnelOrchestratorService>();
builder.Services.AddHostedService<TelemetryService>();
builder.Services.AddHostedService<VncProvisioningService>();
builder.Services.AddHostedService<HeartbeatService>();
builder.Services.AddHostedService<HelperUpdateWatcher>();
builder.Services.AddHostedService<BrokerService>();
builder.Services.AddHostedService<StatusPipeService>();
builder.Services.AddHostedService<RemoteAgent.Diagnostics.DiagModeService>();
builder.Services.AddHostedService<SshAgentService>();
builder.Services.AddSingleton<SshCertService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<SshCertService>());
builder.Services.AddSingleton<RekeyService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<RekeyService>());

// Tokenless self-install: when there is no enrollment but bootstrap.dat exists, enroll now,
// before the host is built and before PostConfigure reads enrollment.json.
var enrollDir = builder.Configuration["Agent:EnrollmentDir"];
await RemoteAgent.Enrollment.BootstrapEnroller.TryEnrollAsync(
    string.IsNullOrWhiteSpace(enrollDir) ? @"C:\ProgramData\RemoteAgent" : enrollDir);

var host = builder.Build();
if (host.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<AgentOptions>>().Value.InsecureServerUrl is { } insecure)
    host.Services.GetRequiredService<ILogger<Program>>().LogError(RemoteAgent.Localization.Strings.Program_InsecureServerUrlRefused, insecure);
var dataLog = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("RemoteAgent.DataDirectory");
foreach (var (folder, result) in securedFolders)
{
    if (!result.Applied) dataLog.LogWarning(RemoteAgent.Localization.Strings.DataDirectory_SecureFailed, folder, result.Error);
    else if (result.Removed > 0) dataLog.LogWarning(RemoteAgent.Localization.Strings.DataDirectory_ItemsRemoved, folder, result.Removed);
}
host.Run();
return 0;
