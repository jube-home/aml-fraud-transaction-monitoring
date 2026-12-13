/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using MessagePack;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Svirfd.Feed;
using Svirfd.Store;

namespace Svirfd
{
    public enum SvirfdMode
    {
        /// <summary>Local with a key that carries the feed grant; otherwise the service's API, with the key if there is one.</summary>
        Auto,

        /// <summary>Every lookup is a call to the service. Works without a key on the open tier.</summary>
        Remote,

        /// <summary>The snapshot and deltas from the service with the key; lookups from memory.</summary>
        Local,

        /// <summary>The snapshot and deltas from a folder of files; lookups from memory. No network.</summary>
        Directory
    }

    /// <summary>How a client gets its data: the service's API, its feed with an API key, or a folder of snapshot and delta files.</summary>
    public sealed class SvirfdOptions
    {
        public SvirfdMode Mode { get; set; } = SvirfdMode.Auto;

        /// <summary>The service, for online use. Default https://svirfd.com.</summary>
        public string BaseUrl { get; set; } = "https://svirfd.com";

        /// <summary>An API key. One whose account carries the feed:read grant makes Local possible; any key raises the remote allowance.</summary>
        public string ApiKey { get; set; } = "";

        /// <summary>A folder holding snapshot-seq*.msgpack and delta-*.msgpack files (as downloaded from the account page). Offline use.</summary>
        public string Directory { get; set; } = "";

        /// <summary>
        /// Online: deltas arrive over the service's event stream the moment they exist; this is how often the client also asks
        /// for anything the stream might have missed. Offline: how often the folder is checked. Default one hour.
        /// </summary>
        public TimeSpan PollInterval { get; set; } = TimeSpan.FromHours(1);

        /// <summary>
        /// Auto mode only: how long to wait before the first retry of a failed Local start (the pause doubles up to ten minutes, and a longer
        /// Retry-After from the service wins). Default 30 seconds.
        /// </summary>
        public TimeSpan LocalRetryPause { get; set; } = TimeSpan.FromSeconds(30);

        /// <summary>
        /// Names your application in the User-Agent every request carries, so the service's logs (and yours) can tell your traffic from
        /// anyone else's: <c>Svirfd-dotnet/0.0.3-Jube</c> for <c>Application = "Jube"</c>. The <c>Svirfd-dotnet/&lt;version&gt;</c> prefix is always
        /// sent. Letters, digits, dot, underscore and dash are kept, anything else is dropped, and it is cut at 40 characters; empty or nothing
        /// left sends the prefix alone. Put a version in it (<c>Jube-2.4.1</c>) if you want to track that too.
        /// </summary>
        public string Application { get; set; } = "";

        /// <summary>
        /// A folder where Local mode keeps the snapshot it downloaded (<c>snapshot-seq*.msgpack</c>, one file, replaced atomically). A restart
        /// loads it and asks the feed only for the changes since its sequence, so it costs no full download (about 75 MB) and the host answers
        /// even while the feed is unreachable. A file that cannot be read, or is for a format this build does not know, is deleted and the
        /// snapshot downloaded. Empty (the default) keeps nothing on disk. Not used in Remote or Directory mode.
        /// </summary>
        public string CacheDirectory { get; set; } = "";

        /// <summary>
        /// When true, <see cref="SvirfdClient.StartAsync"/> settles the mode and returns at once; the snapshot loads in the background with
        /// the same retry and backoff as an Auto fallback, so a slow or refused feed never holds up the host. Auto answers from the service
        /// until the index is ready and then switches; an explicit Local or Directory has no answer until it loads (use
        /// <see cref="SvirfdClient.WaitUntilReadyAsync"/> or the state). Default false: start waits for the load.
        /// </summary>
        public bool BackgroundStart { get; set; }

        /// <summary>No contact with the feed for this long makes the state <see cref="SvirfdState.Stale"/>. Default three hours (three polls).</summary>
        public TimeSpan StaleAfter { get; set; } = TimeSpan.FromHours(3);

        /// <summary>Tag put on every record's served_from, so a consumer can tell local answers from the service's.</summary>
        public string Site { get; set; } = "local";
    }

    /// <summary>
    /// The service's own index and lookup, in your process: loads a snapshot, follows deltas (over the event stream online, from
    /// the folder offline), and answers from memory. Start it once, keep it for the life of the process, and call Lookup as often
    /// as you like. Every delta names the sequence it applies to; a gap means the snapshot is reloaded rather than guessed at.
    /// </summary>
    public sealed class SvirfdClient : IAsyncDisposable
    {
        private readonly SvirfdOptions options;
        private readonly HttpClient http;
        private readonly ILogger logger;
        private readonly IndexStore store = new();
        private readonly CancellationTokenSource stopping = new();
        private Task? loop;
        private Task? streamLoop;
        private readonly SemaphoreSlim applyLock = new(1, 1);
        private volatile bool needSnapshot;
        private readonly ServedFromBlock servedFrom;
        private readonly string userAgent;

        public SvirfdClient(SvirfdOptions options, HttpClient? http = null, ILogger? logger = null)
        {
            this.options = options;
            this.http = http ?? new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
            this.logger = logger ?? NullLogger.Instance;
            servedFrom = new ServedFromBlock(options.Site, null);
            userAgent = UserAgentFor(options.Application);
            switch (options)
            {
                case { Mode: SvirfdMode.Directory, Directory.Length: 0 }:
                    throw new ArgumentException("Directory mode needs a Directory.", nameof(options));
                case { Mode: SvirfdMode.Local, ApiKey.Length: 0 }:
                    throw new ArgumentException("Local mode needs an ApiKey whose account carries the feed grant.",
                        nameof(options));
            }
        }

        /// <summary>The mode actually in use after StartAsync: Auto resolves to Local, Remote or Directory.</summary>
        public SvirfdMode Mode
        {
            get => mode;
            private set => mode = value;
        }

        private volatile SvirfdMode mode = SvirfdMode.Auto;
        private Task? retryLocal;
        private readonly SemaphoreSlim cacheLock = new(1, 1);
        private long cachedSeq = -1;
        private DateTime cachedAt = DateTime.MinValue;
        private static readonly TimeSpan cacheRefresh = TimeSpan.FromMinutes(10);

        /// <summary>Why the Local start failed and the client is answering from the service instead; null when Local is running or was never attempted.</summary>
        public Exception? LastError { get; private set; }

        /// <summary>When Auto will next try to bring Local up after a failed start; null when it is not trying.</summary>
        public DateTimeOffset? NextRetryAt { get; private set; }

        private volatile SvirfdState baseState = SvirfdState.Starting;
        private SvirfdState? lastRaised;
        private readonly Lock stateLock = new();
        private long lastFreshTicks;
        private volatile bool wantLocal;

        /// <summary>
        /// Where the client is: Starting, Remote, LocalReady, FellBackToRemote, Stale or Failed. Stale is worked out when asked, from
        /// <see cref="Staleness"/>, so it is right even between polls.
        /// </summary>
        public SvirfdState State => baseState == SvirfdState.LocalReady && Staleness > options.StaleAfter
            ? SvirfdState.Stale
            : baseState;

        /// <summary>Raised on every change of <see cref="State"/>, on whatever thread caused it; a handler that throws is logged and ignored.</summary>
        public event Action<SvirfdState>? StateChanged;

        /// <summary>
        /// How long since the index last heard from the feed (a snapshot, a delta, or a poll that found nothing new); null when there is no
        /// local index. A failed poll keeps the last good index serving and lets this grow, rather than taking the client out of service.
        /// </summary>
        public TimeSpan? Staleness => Mode == SvirfdMode.Local && store.Ready
            ? DateTime.UtcNow - new DateTime(Interlocked.Read(ref lastFreshTicks), DateTimeKind.Utc)
            : null;

        private void MarkFresh(DateTime? at = null)
        {
            Interlocked.Exchange(ref lastFreshTicks, (at ?? DateTime.UtcNow).Ticks);
        }

        private void SetState(SvirfdState next)
        {
            baseState = next;
            RefreshState();
        }

        private void RefreshState()
        {
            SvirfdState now;
            lock (stateLock)
            {
                now = State;
                if (lastRaised == now)
                {
                    return;
                }

                lastRaised = now;
            }

            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("svirfd: state {State}.", now);
            }

            try
            {
                StateChanged?.Invoke(now);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "svirfd: a StateChanged handler threw.");
            }
        }

        /// <summary>
        /// Completes when lookups answer: the index is loaded, or Remote mode is in use (Auto answers from the service while it loads). Throws
        /// <see cref="InvalidOperationException"/> carrying <see cref="LastError"/> if the client has Failed.
        /// </summary>
        public async Task WaitUntilReadyAsync(CancellationToken ct = default)
        {
            while (!Ready)
            {
                if (State == SvirfdState.Failed)
                {
                    throw new InvalidOperationException("svirfd could not start: " + LastError?.Message, LastError);
                }

                await Task.Delay(TimeSpan.FromMilliseconds(50), ct);
            }
        }

        /// <summary>True once lookups answer: a snapshot is loaded, or the mode is Remote.</summary>
        public bool Ready => Mode == SvirfdMode.Remote || store.Ready;

        /// <summary>The change-log sequence the index is at.</summary>
        public long Seq => store.Current?.LastSeq ?? -1;

        /// <summary>The attribution that came with the snapshot. Show it wherever the data is shown; it is a condition of the licence.</summary>
        public string Attribution { get; private set; } = "";

        public string LicenceUrl { get; private set; } = "";

        /// <summary>Raised after every snapshot load or delta, with the new sequence.</summary>
        public event Action<long>? Updated;

        /// <summary>
        /// Settles the mode and, for Local and Directory, loads the snapshot (waiting for it) and starts following deltas in the
        /// background. In Auto, a key without the feed grant (401 or 403 from the feed) means Remote, as does no key at all.
        /// </summary>
        public async Task StartAsync(CancellationToken ct = default)
        {
            Mode = options.Mode switch
            {
                SvirfdMode.Directory => SvirfdMode.Directory,
                SvirfdMode.Remote => SvirfdMode.Remote,
                SvirfdMode.Local => SvirfdMode.Local,
                _ => options.Directory.Length > 0 ? SvirfdMode.Directory :
                    options.ApiKey.Length > 0 ? SvirfdMode.Local : SvirfdMode.Remote
            };
            wantLocal = Mode == SvirfdMode.Local;
            if (Mode == SvirfdMode.Remote)
            {
                if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation("svirfd: remote mode, every lookup is a call to {BaseUrl}.", options.BaseUrl);
                }

                SetState(SvirfdState.Remote);
                return;
            }

            SetState(SvirfdState.Starting);
            if (options.BackgroundStart)
            {
                // The host is not held up: the load runs as a retry loop with no first pause. Auto answers from the service until it is done.
                var target = Mode;
                if (options.Mode == SvirfdMode.Auto && target == SvirfdMode.Local)
                {
                    Mode = SvirfdMode.Remote;
                }

                retryLocal = Task.Run(() => BringUpAsync(target, null, stopping.Token), CancellationToken.None);
                return;
            }

            try
            {
                if (!await TryLoadCacheAsync(ct))
                {
                    await LoadSnapshotAsync(ct);
                }
            }
            catch (HttpRequestException ex) when (options.Mode == SvirfdMode.Auto &&
                                                  ex.StatusCode is HttpStatusCode.Unauthorized
                                                      or HttpStatusCode.Forbidden)
            {
                Mode = SvirfdMode.Remote;
                LastError = ex;
                SetState(SvirfdState.FellBackToRemote);
                if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation(
                        "svirfd: the key has no feed grant ({Status}); remote mode, every lookup is a call to {BaseUrl}.",
                        (int)ex.StatusCode!, options.BaseUrl);
                }

                return;
            }
            catch (Exception ex) when (options.Mode == SvirfdMode.Auto && Mode == SvirfdMode.Local &&
                                       !ct.IsCancellationRequested && ex is not OperationCanceledException
                                       {
                                           CancellationToken.IsCancellationRequested: true
                                       })
            {
                // Auto promised an answer, not a snapshot: a refused (429), unready (503), broken or unreachable feed, or a download that timed
                // out, means the service answers each lookup for now, and Local is tried again in the background.
                Mode = SvirfdMode.Remote;
                LastError = ex;
                logger.LogWarning(ex,
                    "svirfd: the snapshot download failed ({Reason}); remote mode for now, every lookup is a call to {BaseUrl}, and local mode is retried in the background.",
                    ex.Message, options.BaseUrl);
                NextRetryAt = DateTimeOffset.UtcNow +
                              (ex is SvirfdException { RetryAfter: { } asked } && asked > options.LocalRetryPause
                                  ? asked
                                  : options.LocalRetryPause);
                SetState(SvirfdState.FellBackToRemote);
                retryLocal = Task.Run(() => BringUpAsync(SvirfdMode.Local, ex, stopping.Token), CancellationToken.None);
                return;
            }
            catch (Exception) when (!ct.IsCancellationRequested)
            {
                SetState(SvirfdState.Failed);
                throw;
            }

            SetState(SvirfdState.LocalReady);
            loop = Task.Run(() => FollowAsync(stopping.Token), CancellationToken.None);
            if (Mode == SvirfdMode.Local)
            {
                streamLoop = Task.Run(() => StreamLoopAsync(stopping.Token), CancellationToken.None);
            }
        }

        /// <summary>
        /// Brings the index up in the background, for a start that did not wait (BackgroundStart) or after Auto fell back. With a first failure
        /// it waits before trying (the service's Retry-After when it gave one, else a doubling pause from LocalRetryPause, 30 seconds, to ten
        /// minutes, with jitter); without one it tries at once. On success it moves from Remote to the target mode and starts following. A key
        /// the feed refuses (401, 403) ends the attempts, since that does not heal by waiting: Auto stays on the service, an explicit mode Fails.
        /// </summary>
        private async Task BringUpAsync(SvirfdMode target, Exception? first, CancellationToken ct)
        {
            var failure = first;
            var pause = options.LocalRetryPause;
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    if (failure is not null)
                    {
                        var wait = failure is SvirfdException { RetryAfter: { } asked } && asked > pause
                            ? asked
                            : pause;
                        wait += pause * (Random.Shared.NextDouble() * 0.2);
                        NextRetryAt = DateTimeOffset.UtcNow + wait;
                        await Task.Delay(wait, ct);
                    }

                    if (!await TryLoadCacheAsync(ct))
                    {
                        await LoadSnapshotAsync(ct);
                    }
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    return;
                }
                catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode.Unauthorized
                                                          or HttpStatusCode.Forbidden)
                {
                    LastError = ex;
                    NextRetryAt = null;
                    if (options.Mode == SvirfdMode.Auto)
                    {
                        if (logger.IsEnabled(LogLevel.Information))
                        {
                            logger.LogInformation(
                                "svirfd: the feed refuses the key ({Status}); staying in remote mode.",
                                (int)ex.StatusCode!);
                        }

                        SetState(SvirfdState.FellBackToRemote);
                    }
                    else
                    {
                        logger.LogError("svirfd: the feed refuses the key ({Status}); local mode cannot start.",
                            (int)ex.StatusCode!);
                        SetState(SvirfdState.Failed);
                    }

                    return;
                }
                catch (Exception ex)
                {
                    failure = LastError = ex;
                    pause = TimeSpan.FromTicks(Math.Min(pause.Ticks * 2,
                        Math.Max(TimeSpan.FromMinutes(10).Ticks, options.LocalRetryPause.Ticks)));
                    logger.LogWarning("svirfd: the index is not available yet ({Reason}); {Fallback}.", ex.Message,
                        options.Mode == SvirfdMode.Auto ? "the service keeps answering" : "retrying");
                    if (options.Mode == SvirfdMode.Auto)
                    {
                        SetState(SvirfdState.FellBackToRemote);
                    }

                    continue;
                }

                LastError = null;
                NextRetryAt = null;
                Mode = target;
                SetState(SvirfdState.LocalReady);
                loop = Task.Run(() => FollowAsync(stopping.Token), CancellationToken.None);
                if (target == SvirfdMode.Local)
                {
                    streamLoop = Task.Run(() => StreamLoopAsync(stopping.Token), CancellationToken.None);
                }

                if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation(
                        "svirfd: {Mode} mode is up at sequence {Seq}; lookups now answer from memory.", target, Seq);
                }

                return;
            }
        }

        /// <summary>The record for this address in any mode: from memory locally, from the service remotely.</summary>
        public async Task<IpResponse?> LookupAsync(IPAddress address, CancellationToken ct = default)
        {
            if (Mode != SvirfdMode.Remote)
            {
                return Lookup(address);
            }

            using var req = new HttpRequestMessage(HttpMethod.Get, options.BaseUrl.TrimEnd('/') + "/" + address);
            req.Headers.TryAddWithoutValidation("User-Agent", userAgent);
            if (options.ApiKey.Length > 0)
            {
                req.Headers.Add("X-API-KEY", options.ApiKey);
            }

            using var res = await http.SendAsync(req, ct);
            if (await SvirfdException.FromAsync(res, "lookup", ct) is { } refused)
            {
                throw refused;
            }

            return await System.Text.Json.JsonSerializer.DeserializeAsync(await res.Content.ReadAsStreamAsync(ct),
                ApiJsonContext.Default.IpResponse, ct);
        }

        public Task<IpResponse?> LookupAsync(string address, CancellationToken ct = default)
        {
            return IPAddress.TryParse(address, out var ip) ? LookupAsync(ip, ct) : Task.FromResult<IpResponse?>(null);
        }

        /// <summary>Online: the event stream delivers deltas as they happen; a dropped connection is reopened after a pause.</summary>
        private async Task StreamLoopAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    if (needSnapshot)
                    {
                        await LoadSnapshotAsync(ct);
                        needSnapshot = false;
                    }

                    var since = store.Current?.LastSeq ?? -1;
                    using var res = await http.SendAsync(Request(HttpMethod.Get, $"/feed/stream?since={since}"),
                        HttpCompletionOption.ResponseHeadersRead, ct);
                    if (await SvirfdException.FromAsync(res, "event stream", ct) is { } refused)
                    {
                        throw refused;
                    }

                    await using var stream = await res.Content.ReadAsStreamAsync(ct);
                    await SseReader.ReadAsync(stream, async (name, data) =>
                    {
                        if (name == "resync")
                        {
                            needSnapshot = true;
                            return false;
                        }

                        if (name != "delta")
                        {
                            return true;
                        }

                        try
                        {
                            await ApplyAsync(Convert.FromBase64String(data), ct);
                            return true;
                        }
                        catch (ResyncException)
                        {
                            needSnapshot = true;
                            return false;
                        }
                    }, null, ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    logger.LogWarning("svirfd stream dropped ({Message}); reconnecting in 10s.", ex.Message);
                }

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(needSnapshot ? 2 : 10), ct);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        /// <summary>The record from memory (Local or Directory), or null before the snapshot is loaded. In Remote mode use LookupAsync.</summary>
        public IpResponse? Lookup(IPAddress address)
        {
            return Mode == SvirfdMode.Remote
                ? throw new InvalidOperationException("Remote mode: use LookupAsync.")
                : store.Current is { } s
                    ? Svirfd.Lookup.Resolve(s, address) with { ServedFrom = servedFrom }
                    : null;
        }

        public IpResponse? Lookup(string address)
        {
            return IPAddress.TryParse(address, out var ip) ? Lookup(ip) : null;
        }

        private async Task FollowAsync(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    while (await ApplyNextAsync(ct))
                    {
                    }

                    await SaveCacheAsync(false, ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    break;
                }
                catch (ResyncException)
                {
                    try
                    {
                        await LoadSnapshotAsync(ct);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        logger.LogWarning("svirfd snapshot reload failed ({Message}); serving the last state.",
                            ex.Message);
                    }
                }
                catch (Exception ex)
                {
                    logger.LogWarning("svirfd poll failed ({Message}); serving the last state.", ex.Message);
                }

                RefreshState(); // a poll that kept failing lets the index age into Stale, and one that worked brings it back
                try
                {
                    // Wait out the poll interval, but wake at the moment the index crosses StaleAfter so the state changes when it becomes true.
                    var until = DateTime.UtcNow + options.PollInterval;
                    while (DateTime.UtcNow < until)
                    {
                        var slice = until - DateTime.UtcNow;
                        if (baseState == SvirfdState.LocalReady && Staleness is { } age && age < options.StaleAfter)
                        {
                            slice = TimeSpan.FromTicks(Math.Min(slice.Ticks,
                                (options.StaleAfter - age).Ticks + TimeSpan.TicksPerMillisecond * 10));
                        }

                        await Task.Delay(slice, ct);
                        RefreshState();
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        private async Task LoadSnapshotAsync(CancellationToken ct)
        {
            SnapshotDto dto;
            string? downloaded = null;
            if (Mode == SvirfdMode.Directory)
            {
                var latest = Directory.EnumerateFiles(options.Directory, "snapshot-seq*.msgpack")
                    .Select(p => (Path: p, Seq: SeqOf(Path.GetFileName(p), "snapshot-seq", ".msgpack")))
                    .Where(x => x.Seq >= 0).OrderByDescending(x => x.Seq).FirstOrDefault();
                if (latest.Path is null)
                {
                    throw new FileNotFoundException($"No snapshot-seq*.msgpack in {options.Directory}.");
                }

                await using var file = File.OpenRead(latest.Path);
                dto = await MessagePackSerializer.DeserializeAsync<SnapshotDto>(file, FeedCodec.Options, ct);
            }
            else
            {
                using var res = await http.SendAsync(Request(HttpMethod.Get, "/feed/snapshot"),
                    HttpCompletionOption.ResponseHeadersRead, ct);
                if (await SvirfdException.FromAsync(res, "snapshot download", ct) is { } refused)
                {
                    throw refused;
                }

                await using var stream = await res.Content.ReadAsStreamAsync(ct);
                if (CachePath() is not null && Mode != SvirfdMode.Directory)
                {
                    // Keep the bytes as they arrive: the file is the cache once the snapshot has installed.
                    Directory.CreateDirectory(options.CacheDirectory);
                    downloaded = Path.Combine(options.CacheDirectory,
                        "download-" + Guid.NewGuid().ToString("N") + ".tmp");
                    await using (var tmp = File.Create(downloaded))
                    {
                        await stream.CopyToAsync(tmp, ct);
                    }

                    await using var again = File.OpenRead(downloaded);
                    dto = await MessagePackSerializer.DeserializeAsync<SnapshotDto>(again, FeedCodec.Options, ct);
                }
                else
                {
                    dto = await MessagePackSerializer.DeserializeAsync<SnapshotDto>(stream, FeedCodec.Options, ct);
                }
            }

            try
            {
                var installed = await InstallAsync(dto, ct);
                if (downloaded is not null && installed)
                {
                    await PromoteDownloadAsync(downloaded, dto, ct);
                    downloaded = null;
                }
            }
            finally
            {
                if (downloaded is not null)
                {
                    TryDelete(downloaded);
                }
            }
        }

        /// <summary>Puts a decoded snapshot in service. False when the index held is newer than the snapshot, which then stays unused.</summary>
        private async Task<bool> InstallAsync(SnapshotDto dto, CancellationToken ct, bool fromCache = false)
        {
            if (dto.Version > FeedCodec.Version)
            {
                throw new InvalidOperationException(
                    $"Snapshot format {dto.Version} is newer than this package understands ({FeedCodec.Version}); update the Svirfd package.");
            }

            await applyLock.WaitAsync(ct);
            try
            {
                var snap = FeedCodec.FromDto(dto);
                if (store.Current is { } held && snap.LastSeq < held.LastSeq)
                {
                    // The service is still serving the snapshot from before its reload; keep the newer index rather than go back.
                    logger.LogWarning(
                        "Snapshot from the service (seq {Seq}) is older than the index held (seq {Current}); keeping the index and retrying in 60 s.",
                        snap.LastSeq, held.LastSeq);
                    applyLock.Release();
                    await Task.Delay(TimeSpan.FromSeconds(60), ct);
                    return false;
                }

                store.Set(snap);
            }
            finally
            {
                if (applyLock.CurrentCount == 0)
                {
                    applyLock.Release();
                }
            }

            Attribution = dto.Attribution;
            LicenceUrl = dto.LicenceUrl;
            MarkFresh(fromCache ? dto.LoadedAt : null);
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("svirfd snapshot loaded at seq {Seq}. {Attribution} Licence: {Licence}",
                    store.Current!.LastSeq,
                    dto.Attribution, dto.LicenceUrl);
            }

            Updated?.Invoke(store.Current!.LastSeq);
            return true;
        }

        /// <summary>The cache folder's snapshot file for a sequence, or null when no cache is configured.</summary>
        private string? CachePath(long seq = 0)
        {
            return options.CacheDirectory.Length == 0
                ? null
                : Path.Combine(options.CacheDirectory, $"snapshot-seq{seq}.msgpack");
        }

        private static void TryDelete(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }

        /// <summary>The cache file becomes the one for this sequence and older ones go. A cache that cannot be written is a warning, never a failure.</summary>
        private async Task PromoteDownloadAsync(string tmp, SnapshotDto dto, CancellationToken ct)
        {
            await cacheLock.WaitAsync(ct);
            try
            {
                File.Move(tmp, CachePath(dto.LastSeq)!, true);
                RemoveOtherCacheFiles(dto.LastSeq);
                cachedSeq = dto.LastSeq;
                cachedAt = DateTime.UtcNow;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(
                    "svirfd: the snapshot could not be kept in {Directory} ({Message}); the next start downloads it again.",
                    options.CacheDirectory, ex.Message);
            }
            finally
            {
                cacheLock.Release();
            }
        }

        private void RemoveOtherCacheFiles(long keepSeq)
        {
            foreach (var f in Directory.EnumerateFiles(options.CacheDirectory, "*.tmp"))
            {
                if (DateTime.UtcNow - File.GetLastWriteTimeUtc(f) > TimeSpan.FromHours(1))
                {
                    TryDelete(f); // left by a start or a stop that did not finish
                }
            }

            foreach (var f in Directory.EnumerateFiles(options.CacheDirectory, "snapshot-seq*.msgpack"))
            {
                if (SeqOf(Path.GetFileName(f), "snapshot-seq", ".msgpack") != keepSeq)
                {
                    TryDelete(f);
                }
            }
        }

        /// <summary>
        /// Loads the newest cached snapshot, if there is one and it reads; the deltas since its sequence then arrive the usual way. A file that
        /// does not decode or is for an unknown format is removed. False means nothing was loaded and the snapshot must be downloaded.
        /// </summary>
        private async Task<bool> TryLoadCacheAsync(CancellationToken ct)
        {
            if (!wantLocal || options.CacheDirectory.Length == 0 || !Directory.Exists(options.CacheDirectory))
            {
                return false;
            }

            var latest = Directory.EnumerateFiles(options.CacheDirectory, "snapshot-seq*.msgpack")
                .Select(p => (Path: p, Seq: SeqOf(Path.GetFileName(p), "snapshot-seq", ".msgpack")))
                .Where(x => x.Seq >= 0).OrderByDescending(x => x.Seq).FirstOrDefault();
            if (latest.Path is null)
            {
                return false;
            }

            try
            {
                SnapshotDto dto;
                await using (var file = File.OpenRead(latest.Path))
                {
                    dto = await MessagePackSerializer.DeserializeAsync<SnapshotDto>(file, FeedCodec.Options, ct);
                }

                FeedCodec.CheckVersion(dto.Version);
                if (!await InstallAsync(dto, ct, true))
                {
                    return false;
                }

                cachedSeq = dto.LastSeq;
                cachedAt = DateTime.UtcNow;
                if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation(
                        "svirfd: started from the cached snapshot at seq {Seq}; only the changes since are fetched.",
                        dto.LastSeq);
                }

                return true;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning("svirfd: the cached snapshot {File} is not usable ({Message}); downloading it again.",
                    Path.GetFileName(latest.Path), ex.Message);
                TryDelete(latest.Path);
                return false;
            }
        }

        /// <summary>
        /// Writes the index as it is now over the cache, so a restart resumes close to here and not from the downloaded snapshot. Skipped when
        /// the cache is off, when nothing moved, and (unless <paramref name="force"/>) when it was written less than ten minutes ago.
        /// </summary>
        private async Task SaveCacheAsync(bool force, CancellationToken ct)
        {
            if (!wantLocal || Mode != SvirfdMode.Local || options.CacheDirectory.Length == 0 ||
                store.Current is not { } current ||
                current.LastSeq == cachedSeq || (!force && DateTime.UtcNow - cachedAt < cacheRefresh))
            {
                return;
            }

            await cacheLock.WaitAsync(ct);
            var tmp = Path.Combine(options.CacheDirectory, "save-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                Directory.CreateDirectory(options.CacheDirectory);
                var dto = FeedCodec.ToDto(current);
                dto.Attribution = Attribution;
                dto.LicenceUrl = LicenceUrl;
                await using (var file = File.Create(tmp))
                {
                    await MessagePackSerializer.SerializeAsync(file, dto, FeedCodec.Options, ct);
                }

                File.Move(tmp, CachePath(current.LastSeq)!, true);
                RemoveOtherCacheFiles(current.LastSeq);
                cachedSeq = current.LastSeq;
                cachedAt = DateTime.UtcNow;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning("svirfd: the cache in {Directory} could not be refreshed ({Message}).",
                    options.CacheDirectory, ex.Message);
            }
            finally
            {
                TryDelete(tmp);
                cacheLock.Release();
            }
        }

        /// <summary>Applies the next delta if there is one. False when current; throws ResyncException when no delta applies.</summary>
        private async Task<bool> ApplyNextAsync(CancellationToken ct)
        {
            var current = store.Current ?? throw new ResyncException();
            byte[] bytes;
            if (Mode == SvirfdMode.Directory)
            {
                // Several files can start at the same sequence (a delta and a downloaded pack): the one reaching furthest wins.
                var next = Directory.EnumerateFiles(options.Directory, $"delta-{current.LastSeq}-*.msgpack")
                    .OrderByDescending(p => SeqOf(Path.GetFileName(p), $"delta-{current.LastSeq}-", ".msgpack"))
                    .FirstOrDefault();
                if (next is null)
                {
                    // Nothing contiguous. If a newer snapshot has appeared, the folder was refreshed wholesale: take it.
                    var newer = Directory.EnumerateFiles(options.Directory, "snapshot-seq*.msgpack")
                        .Any(p => SeqOf(Path.GetFileName(p), "snapshot-seq", ".msgpack") > current.LastSeq);
                    return newer ? throw new ResyncException() : false;
                }

                bytes = await File.ReadAllBytesAsync(next, ct);
            }
            else
            {
                using var res = await http.SendAsync(Request(HttpMethod.Get, $"/feed/changes?since={current.LastSeq}"),
                    ct);
                // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
                switch (res.StatusCode)
                {
                    case HttpStatusCode.NoContent:
                        MarkFresh(); // the feed answered and there is nothing new: the index is current
                        return false;
                    case HttpStatusCode.Conflict:
                        throw new ResyncException();
                }

                if (await SvirfdException.FromAsync(res, "delta poll", ct) is { } refused)
                {
                    throw refused;
                }

                bytes = await res.Content.ReadAsByteArrayAsync(ct);
            }

            return await ApplyAsync(bytes, ct);
        }

        /// <summary>True when applied; false when it was already applied through the other path; throws when it skips ahead.</summary>
        private async Task<bool> ApplyAsync(byte[] bytes, CancellationToken ct)
        {
            var delta = FeedCodec.FromDto(MessagePackSerializer.Deserialize<DeltaDto>(bytes, FeedCodec.Options, ct));
            await applyLock.WaitAsync(ct);
            try
            {
                var current = store.Current ?? throw new ResyncException();
                if (delta.FromSeq > current.LastSeq)
                {
                    throw new ResyncException();
                }

                if (delta.FromSeq < current.LastSeq)
                {
                    return false;
                }

                store.Set(delta.Apply(current));
            }
            finally
            {
                applyLock.Release();
            }

            MarkFresh();
            Updated?.Invoke(delta.ToSeq);
            return true;
        }

        /// <summary>The package's own product token, <c>Svirfd-dotnet/0.0.3</c>: its assembly's informational version without the commit stamp.</summary>
        internal static string ProductToken { get; } = "Svirfd-dotnet/" + PackageVersion();

        private static string PackageVersion()
        {
            var v = typeof(SvirfdClient).Assembly
                .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
                .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()
                ?.InformationalVersion;
            v = v?.Split('+')[0];
            return string.IsNullOrWhiteSpace(v)
                ? typeof(SvirfdClient).Assembly.GetName().Version?.ToString(3) ?? "0"
                : v;
        }

        /// <summary>The User-Agent for an application name: the product token, then "-" and the name cleaned to token characters.</summary>
        internal static string UserAgentFor(string? application)
        {
            var clean = new string((application ?? "")
                    .Where(c => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '.' or '_' or '-')
                    .Take(40).ToArray())
                .Trim('-', '.', '_');
            return clean.Length == 0 ? ProductToken : ProductToken + "-" + clean;
        }

        private HttpRequestMessage Request(HttpMethod method, string path)
        {
            var req = new HttpRequestMessage(method, options.BaseUrl.TrimEnd('/') + path);
            req.Headers.TryAddWithoutValidation("User-Agent", userAgent);
            req.Headers.Add("X-API-KEY", options.ApiKey);
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(FeedCodec.ContentType));
            return req;
        }

        private static long SeqOf(string name, string prefix, string suffix)
        {
            return name.StartsWith(prefix) && name.EndsWith(suffix) &&
                   long.TryParse(name[prefix.Length..^suffix.Length], out var seq)
                ? seq
                : -1;
        }

        private int disposed;

        /// <summary>Stops the follow loops and releases the client. Safe to call more than once, as IAsyncDisposable requires: `await using` and an explicit call may both run.</summary>
        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref disposed, 1) == 1)
            {
                return;
            }

            await stopping.CancelAsync();
            if (retryLocal is { } retrying)
            {
                try
                {
                    await retrying; // it may be about to start the loops, so they are read after it ends
                }
                catch (OperationCanceledException)
                {
                }
            }

            foreach (var t in new[] { loop, streamLoop })
            {
                if (t is null)
                {
                    continue;
                }

                try
                {
                    await t;
                }
                catch (OperationCanceledException)
                {
                }
            }

            await SaveCacheAsync(true, CancellationToken.None); // the last state, so the next start resumes from here
            stopping.Dispose();
        }
    }
}