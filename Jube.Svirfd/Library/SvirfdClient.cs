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
        /// <summary>
        /// With a key, Local, and the lookup API is never called, so looked-up addresses stay on this machine: until an index is loaded
        /// <see cref="SvirfdClient.Lookup(string)"/> is null and <see cref="SvirfdClient.Ready"/> is false, whatever the feed's failure (a refused key is
        /// <see cref="SvirfdState.KeyRefused"/>), and the feed is retried with backoff. Without a key, Remote.
        /// </summary>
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

        /// <summary>The service's API, for online lookups. Default https://svirfd.com.</summary>
        public string BaseUrl { get; set; } = DefaultBaseUrl;

        /// <summary>The service's address.</summary>
        public const string DefaultBaseUrl = "https://svirfd.com";

        /// <summary>The dataset host, which serves the feed and nothing else, so that it can move to a CDN with no client change.</summary>
        public const string DefaultFeedUrl = "https://data.svirfd.com";

        /// <summary>
        /// Where the snapshot, deltas and event stream come from. Empty (the default) means <see cref="DefaultFeedUrl"/> when
        /// <see cref="BaseUrl"/> is the default, and <see cref="BaseUrl"/> when that has been changed. Only when it is the default is a
        /// DNS or connection failure answered by trying <see cref="BaseUrl"/> instead (logged once), so a client released before the dataset host
        /// existed still works. The API key goes only to the feed host and <see cref="BaseUrl"/>, and a redirect to another host is never followed
        /// with it. A custom HttpClient passed to the client must not follow redirects itself (the default one does not).
        /// </summary>
        public string FeedUrl { get; set; } = "";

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
        /// How long a snapshot download may go without a single byte before it fails as a dropped connection and is retried. It is not a
        /// limit on the whole download. Default 60 seconds.
        /// </summary>
        public TimeSpan SnapshotStallTimeout { get; set; } = TimeSpan.FromSeconds(60);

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
        /// the same retry and backoff as a failed start, so a slow or refused feed never holds up the host. Until the index is loaded there is
        /// no answer, and in Auto with a key the service API is never used instead (use <see cref="SvirfdClient.WaitUntilReadyAsync"/> or the
        /// state). Default false: start waits for the load, and in Auto a failing feed still does not fail the host.
        /// </summary>
        public bool BackgroundStart { get; set; }

        /// <summary>No contact with the feed for this long makes the state <see cref="SvirfdState.Stale"/>. Default three hours (three polls).</summary>
        public TimeSpan StaleAfter { get; set; } = TimeSpan.FromHours(3);

        public TimeSpan FullReloadAfter { get; set; } = TimeSpan.FromHours(48);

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
        private const long MaxSnapshotBytes = 1L << 30;
        private volatile bool needCatchUp;
        private readonly SemaphoreSlim catchUpLock = new(1, 1);
        private volatile bool reloadHeldBack;
        private long lastCurrentTicks;
        private readonly ServedFromBlock servedFrom;
        private readonly string userAgent;

        private readonly string feedBase;
        private readonly string apiBase;
        private readonly bool feedIsDefault;
        private int fellBackLogged;

        public SvirfdClient(SvirfdOptions options, HttpClient? http = null, ILogger? logger = null)
        {
            this.options = options;
            // Redirects are followed by this class, to the same host only: a handler that follows them would send the key's header anywhere.
            this.http = http ?? new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false })
                { Timeout = TimeSpan.FromMinutes(10) };
            this.logger = logger ?? NullLogger.Instance;
            servedFrom = new ServedFromBlock(options.Site, null);
            apiBase = options.BaseUrl.TrimEnd('/');
            feedIsDefault = options.FeedUrl.Length == 0 && string.Equals(apiBase, SvirfdOptions.DefaultBaseUrl,
                StringComparison.OrdinalIgnoreCase);
            feedBase = options.FeedUrl.Length > 0 ? options.FeedUrl.TrimEnd('/') :
                feedIsDefault ? SvirfdOptions.DefaultFeedUrl : apiBase;
            userAgent = UserAgentFor(options.Application);
            if (options.FeedUrl.Length > 0 && !(Uri.TryCreate(options.FeedUrl, UriKind.Absolute, out var feedUri) &&
                                                feedUri.Scheme is "http" or "https"))
            {
                throw new ArgumentException("FeedUrl must be an absolute http or https address.", nameof(options));
            }

            // ReSharper disable once ConvertIfStatementToSwitchStatement
            if (options is { Mode: SvirfdMode.Directory, Directory.Length: 0 })
            {
                throw new ArgumentException("Directory mode needs a Directory.", nameof(options));
            }

            if (options is { Mode: SvirfdMode.Local, ApiKey.Length: 0 })
            {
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
        /// Where the client is: Starting, Remote, LocalReady, KeyRefused, Stale or Failed. Stale is worked out when asked, from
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
            Interlocked.Exchange(ref lastCurrentTicks, (at ?? DateTime.UtcNow).Ticks);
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
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                logger.LogWarning(ex, "svirfd: a StateChanged handler threw.");
            }
        }

        /// <summary>
        /// Completes when lookups answer: the index is loaded, or Remote mode is in use. Throws
        /// <see cref="InvalidOperationException"/> carrying <see cref="LastError"/> if the client has Failed.
        /// </summary>
        public async Task WaitUntilReadyAsync(CancellationToken ct = default)
        {
            while (!Ready)
            {
                if (State == SvirfdState.Failed || (State == SvirfdState.KeyRefused && !Ready))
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
        /// background. In Auto, a key means Local and no key means Remote. A key the feed refuses (401 or 403) is not a reason to call the
        /// API: the state becomes <see cref="SvirfdState.KeyRefused"/>, <see cref="LastError"/> says why, and the feed is retried with backoff.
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
                // The host is not held up: the load runs as a retry loop with no first pause. Until it is done there is no answer (Lookup is null).
                retryLocal = Task.Run(() => BringUpAsync(Mode, null, stopping.Token), CancellationToken.None);
                return;
            }

            try
            {
                if (!await TryLoadCacheAsync(ct))
                {
                    await LoadSnapshotAsync(ct);
                }
            }
            catch (HttpRequestException ex) when (options.Mode == SvirfdMode.Auto && Mode == SvirfdMode.Local &&
                                                  IsRefused(ex))
            {
                // The key is wrong or has no feed grant. The API is not a substitute for what the key was meant to unlock: say so, and keep trying.
                KeyRefused(ex);
                NextRetryAt = DateTimeOffset.UtcNow + options.LocalRetryPause;
                retryLocal = Task.Run(() => BringUpAsync(SvirfdMode.Local, ex, stopping.Token), CancellationToken.None);
                return;
            }
            catch (Exception ex) when (options.Mode == SvirfdMode.Auto && Mode == SvirfdMode.Local &&
                                       !ct.IsCancellationRequested && ex is not OperationCanceledException
                                       {
                                           CancellationToken.IsCancellationRequested: true
                                       })
            {
                // A rate-limited (429), unready (503), broken or unreachable feed, or a download that timed out does not fail the host: start
                // returns, there is no answer yet (the API is never a stand-in, lookups stay on this machine), and the load is retried behind it.
                LastError = ex;
                logger.LogWarning(ex,
                    "svirfd: the snapshot download failed ({Reason}); there is no index yet and the load is retried in the background.",
                    ex.Message);
                NextRetryAt = DateTimeOffset.UtcNow +
                              (ex is SvirfdException { RetryAfter: { } asked } && asked > options.LocalRetryPause
                                  ? asked
                                  : options.LocalRetryPause);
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
        /// the feed refuses (401, 403) ends the attempts of an explicit mode, which Fails; Auto reports <see cref="SvirfdState.KeyRefused"/>, does not
        /// call the API, and keeps trying at the same backoff, since a grant can be added to the account at any time.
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
                catch (HttpRequestException ex) when (IsRefused(ex) && options.Mode != SvirfdMode.Auto)
                {
                    LastError = ex;
                    NextRetryAt = null;
                    logger.LogError("svirfd: the feed refuses the key ({Status}); local mode cannot start.",
                        (int)ex.StatusCode!);
                    SetState(SvirfdState.Failed);
                    return;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    failure = ex;
                    pause = TimeSpan.FromTicks(Math.Min(pause.Ticks * 2,
                        Math.Max(TimeSpan.FromMinutes(10).Ticks, options.LocalRetryPause.Ticks)));
                    if (IsRefused(ex))
                    {
                        Mode = target; // no more calls to the API while the key is refused
                        KeyRefused((HttpRequestException)ex);
                    }
                    else if (baseState == SvirfdState.KeyRefused)
                    {
                        logger.LogWarning(
                            "svirfd: the feed could not be reached ({Reason}); the key was refused when it last answered.",
                            ex.Message);
                    }
                    else
                    {
                        LastError = ex;
                        logger.LogWarning("svirfd: the index is not available yet ({Reason}); retrying.", ex.Message);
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

        private static bool IsRefused(Exception ex)
        {
            return ex is HttpRequestException { StatusCode: HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden };
        }

        /// <summary>The feed said 401 or 403: an error for the operator to fix, kept in LastError and the state; whatever index is loaded keeps answering.</summary>
        private void KeyRefused(HttpRequestException ex)
        {
            LastError = ex;
            logger.LogError(
                "svirfd: the feed refuses the API key ({Status}): it is wrong, revoked, or its account has no feed:read grant. {Serving} The service API is not used instead; the feed is retried with backoff.",
                (int)ex.StatusCode!,
                store.Ready ? "The index already loaded keeps answering." : "There is no index to answer from yet.");
            SetState(SvirfdState.KeyRefused);
        }

        /// <summary>The feed accepted the key again: the refusal is over.</summary>
        private void KeyAccepted()
        {
            if (baseState != SvirfdState.KeyRefused || !store.Ready)
            {
                return;
            }

            LastError = null;
            NextRetryAt = null;
            SetState(SvirfdState.LocalReady);
        }

        /// <summary>Records a failure of a running Local client; true when it was a refused key (already logged).</summary>
        private bool NoteRefused(Exception ex)
        {
            if (Mode != SvirfdMode.Local || !IsRefused(ex))
            {
                return false;
            }

            KeyRefused((HttpRequestException)ex);
            return true;
        }

        /// <summary>
        /// A request to the feed host (the snapshot, changes, stream). On the default host only, a DNS or connection failure (no response at all) is
        /// tried again against <see cref="SvirfdOptions.BaseUrl"/>, for this request only and logged once; the host is tried first every time.
        /// </summary>
        private async Task<HttpResponseMessage> SendFeedAsync(string path, string what, HttpCompletionOption completion,
            CancellationToken ct)
        {
            try
            {
                return await SendWithinAsync(feedBase, path, what, completion, ct);
            }
            catch (HttpRequestException ex) when (feedIsDefault && ex.StatusCode is null)
            {
                if (Interlocked.Exchange(ref fellBackLogged, 1) == 0)
                {
                    logger.LogWarning(
                        "svirfd: {Feed} could not be reached ({Reason}); using {Base} for the feed instead, and trying it again each time.",
                        feedBase, ex.Message, apiBase);
                }

                return await SendWithinAsync(apiBase, path, what, completion, ct);
            }
        }

        private async Task<HttpResponseMessage> SendWithinAsync(string root, string path, string what,
            HttpCompletionOption completion,
            CancellationToken ct)
        {
            using var within = CancellationTokenSource.CreateLinkedTokenSource(ct);
            within.CancelAfter(options.SnapshotStallTimeout);
            try
            {
                return await SendAsync(root, path, what, true, completion, within.Token);
            }
            catch (OperationCanceledException ex) when (!ct.IsCancellationRequested)
            {
                throw new HttpRequestException($"The {what} did not answer within {options.SnapshotStallTimeout}.", ex);
            }
        }

        /// <summary>
        /// One GET with the key. Redirects are followed here, to the same host only (or its https), so the key never reaches another host;
        /// anything else is refused with the redirect's status.
        /// </summary>
        private async Task<HttpResponseMessage> SendAsync(string root, string path, string what, bool feed,
            HttpCompletionOption completion, CancellationToken ct)
        {
            var uri = new Uri(root + path);
            for (var hop = 0;; hop++)
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, uri);
                req.Headers.TryAddWithoutValidation("User-Agent", userAgent);
                if (options.ApiKey.Length > 0)
                {
                    req.Headers.Add("X-API-KEY", options.ApiKey);
                }

                if (feed)
                {
                    req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(FeedCodec.ContentType));
                }

                var res = await http.SendAsync(req, completion, ct);
                if ((int)res.StatusCode is not (301 or 302 or 303 or 307 or 308))
                {
                    return res;
                }

                var to = res.Headers.Location is { } l ? l.IsAbsoluteUri ? l : new Uri(uri, l) : null;
                var status = res.StatusCode;
                res.Dispose();
                var sameHost = IsSameHost(uri, to);
                if (!sameHost || hop >= 4)
                {
                    throw new HttpRequestException(
                        $"svirfd: {what} was redirected to {to?.Host ?? "nowhere"}; the key is not sent to another host.",
                        null, status);
                }

                uri = to!;
            }
        }

        /// <summary>The record for this address in any mode: from memory locally, from the service remotely.</summary>
        public async Task<IpResponse?> LookupAsync(IPAddress address, CancellationToken ct = default)
        {
            if (Mode != SvirfdMode.Remote)
            {
                return Lookup(address);
            }

            using var res = await SendAsync(apiBase, "/" + address, "lookup", false,
                HttpCompletionOption.ResponseContentRead, ct);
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
            var refusals = 0;
            while (!ct.IsCancellationRequested)
            {
                var asked = TimeSpan.Zero;
                try
                {
                    if (needCatchUp)
                    {
                        await CatchUpAsync(ct);
                        needCatchUp = false;
                    }

                    var since = store.Current?.LastSeq ?? -1;
                    using var res = await SendFeedAsync($"/feed/stream?since={since}", "event stream",
                        HttpCompletionOption.ResponseHeadersRead, ct);
                    if (await SvirfdException.FromAsync(res, "event stream", ct) is { } refused)
                    {
                        throw refused;
                    }

                    refusals = 0;
                    KeyAccepted();

                    await using var stream = await res.Content.ReadAsStreamAsync(ct);
                    await SseReader.ReadAsync(stream, async (name, data) =>
                    {
                        if (name == "resync")
                        {
                            needCatchUp = true;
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
                            needCatchUp = true;
                            return false;
                        }
                    }, null, ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    asked = ex is SvirfdException { RetryAfter: { } ra } ? ra : TimeSpan.Zero;
                    if (NoteRefused(ex))
                    {
                        refusals++;
                    }
                    else
                    {
                        logger.LogWarning("svirfd stream dropped ({Message}); reconnecting in 10s.", ex.Message);
                    }
                }

                try
                {
                    // A refused key backs off, 10 s doubling to ten minutes; anything else reconnects at once.
                    var wait = refusals > 0 ? Math.Min(10 * Math.Pow(2, Math.Min(refusals, 6)), 600) :
                        reloadHeldBack ? 600 :
                        needCatchUp ? 2 : 10;
                    // What the service asked for wins when it is longer (bounded to a day); lookups carry on from memory meanwhile.
                    var pause = TimeSpan.FromSeconds(wait);
                    await Task.Delay(
                        asked > pause ? TimeSpan.FromTicks(Math.Min(asked.Ticks, TimeSpan.FromHours(24).Ticks)) : pause,
                        ct);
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
                    await CatchUpAsync(ct);
                    await SaveCacheAsync(false, ct);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    if (!NoteRefused(ex))
                    {
                        logger.LogWarning("svirfd poll failed ({Message}); serving the last state.", ex.Message);
                    }
                }

                RefreshState(); // a poll that kept failing lets the index age into Stale, and one that worked brings it back
                try
                {
                    // Wait out the poll interval, but wake at the moment the index crosses StaleAfter so the state changes when it becomes true.
                    var until = DateTime.UtcNow + options.PollInterval;
                    while (until - DateTime.UtcNow is var slice && slice > TimeSpan.Zero)
                    {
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
            string? downloaded = null;
            try
            {
                SnapshotDto dto;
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
                    dto = await SnapshotReader.ReadAsync(file, ct);
                }
                else
                {
                    using var res = await SendFeedAsync("/feed/snapshot", "snapshot download",
                        HttpCompletionOption.ResponseHeadersRead, ct);
                    if (await SvirfdException.FromAsync(res, "snapshot download", ct) is { } refused)
                    {
                        throw refused;
                    }

                    await using var stream = new StallGuardStream(await res.Content.ReadAsStreamAsync(ct),
                        options.SnapshotStallTimeout,
                        MaxSnapshotBytes);
                    if (CachePath() is not null && Mode != SvirfdMode.Directory)
                    {
                        // Keep the bytes as they arrive: the file is the cache once the snapshot has installed.
                        Directory.CreateDirectory(options.CacheDirectory);
                        downloaded = Path.Join(options.CacheDirectory,
                            "download-" + Guid.NewGuid().ToString("N") + ".tmp");
                        await using (var tmp = File.Create(downloaded))
                        {
                            await stream.CopyToAsync(tmp, ct);
                        }

                        await using var again = File.OpenRead(downloaded);
                        dto = await SnapshotReader.ReadAsync(again, ct);
                    }
                    else
                    {
                        dto = await SnapshotReader.ReadAsync(stream, ct);
                    }
                }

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
            if (dto.MinReaderVersion > FeedCodec.Version)
            {
                throw new InvalidOperationException(
                    $"Snapshot format {dto.Version} needs a reader of version {dto.MinReaderVersion} or later; this package reads {FeedCodec.Version}. Update the Svirfd package.");
            }

            var older = false;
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
                    older = true;
                }
                else
                {
                    store.Set(snap);
                }
            }
            finally
            {
                // Released exactly once, by the holder. (Until 2026-11-08 the wait below ran inside the lock and the finally released
                // whenever the count was zero, which released a lock a stream delta had taken meanwhile.)
                applyLock.Release();
            }

            if (older)
            {
                await Task.Delay(TimeSpan.FromSeconds(60), ct);
                return false;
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
            KeyAccepted();
            return true;
        }

        /// <summary>The cache folder's snapshot file for a sequence, or null when no cache is configured.</summary>
        private string? CachePath(long seq = 0)
        {
            return options.CacheDirectory.Length == 0
                ? null
                : Path.Join(options.CacheDirectory, $"snapshot-seq{seq}.msgpack");
        }

        private static bool IsSameHost(Uri uri, Uri? to)
        {
            if (to is null || !string.Equals(to.Host, uri.Host, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var sameOrigin = to.Scheme == uri.Scheme && to.Port == uri.Port;
            var upgradedToHttps = uri.Scheme == Uri.UriSchemeHttp && to.Scheme == Uri.UriSchemeHttps &&
                                  to.IsDefaultPort;

            return sameOrigin || upgradedToHttps;
        }

        private static void TryDelete(string path)
        {
            try
            {
                File.Delete(path);
            }
            // codeql[cs/empty-catch-block]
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
            foreach (var f in Directory.EnumerateFiles(options.CacheDirectory, "*.tmp")
                         .Where(f => DateTime.UtcNow - File.GetLastWriteTimeUtc(f) > TimeSpan.FromHours(1)))
            {
                TryDelete(f); // left by a start or a stop that did not finish
            }

            foreach (var f in Directory.EnumerateFiles(options.CacheDirectory, "snapshot-seq*.msgpack")
                         .Where(f => SeqOf(Path.GetFileName(f), "snapshot-seq", ".msgpack") != keepSeq))
            {
                TryDelete(f);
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
                    dto = await SnapshotReader.ReadAsync(file, ct);
                }

                FeedCodec.CheckVersion(dto.Version);
                if (!await InstallAsync(dto, ct, true))
                {
                    return false;
                }

                Interlocked.Exchange(ref lastCurrentTicks, File.GetLastWriteTimeUtc(latest.Path).Ticks);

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
            var tmp = Path.Join(options.CacheDirectory, "save-" + Guid.NewGuid().ToString("N") + ".tmp");
            var spoolPath = tmp + ".spool";
            try
            {
                Directory.CreateDirectory(options.CacheDirectory);
                var attribution = Attribution;
                var licenceUrl = LicenceUrl;
                // Written a chunk at a time, off this thread; the compressed blocks wait in a spool file beside the temporary one.
                await Task.Run(() =>
                {
                    using var file = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 81920);
                    using var spool = new FileStream(spoolPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None,
                        81920);
                    SnapshotWriter.Write(current, attribution, licenceUrl, file, spool);
                }, ct);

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
                TryDelete(spoolPath);
                cacheLock.Release();
            }
        }

        private async Task CatchUpAsync(CancellationToken ct)
        {
            await catchUpLock.WaitAsync(ct);
            try
            {
                await ReplayOrReloadAsync(ct);
            }
            finally
            {
                catchUpLock.Release();
            }
        }

        private async Task ReplayOrReloadAsync(CancellationToken ct)
        {
            try
            {
                while (await ApplyNextAsync(ct))
                {
                    continue;
                }
            }
            catch (ResyncException)
            {
                var behind = DateTime.UtcNow - new DateTime(Interlocked.Read(ref lastCurrentTicks), DateTimeKind.Utc);
                if (Mode == SvirfdMode.Local && store.Ready && behind < options.FullReloadAfter)
                {
                    if (!reloadHeldBack)
                    {
                        logger.LogWarning(
                            "svirfd: no delta applies at sequence {Seq}; the loaded index keeps answering, and the dataset is downloaded again only once it is {Limit} behind.",
                            store.Current?.LastSeq, options.FullReloadAfter);
                    }

                    reloadHeldBack = true;

                    return;
                }

                await LoadSnapshotAsync(ct);
            }

            reloadHeldBack = false;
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
                    if (newer)
                    {
                        throw new ResyncException();
                    }

                    return false;
                }

                bytes = await File.ReadAllBytesAsync(next, ct);
            }
            else
            {
                using var res = await SendFeedAsync($"/feed/changes?since={current.LastSeq}", "delta poll",
                    HttpCompletionOption.ResponseContentRead, ct);
                // ReSharper disable once ConvertIfStatementToSwitchStatement
                if (res.StatusCode == HttpStatusCode.NoContent)
                {
                    KeyAccepted();
                    MarkFresh(); // the feed answered and there is nothing new: the index is current
                    return false;
                }

                if (res.StatusCode == HttpStatusCode.Conflict)
                {
                    KeyAccepted();
                    throw new ResyncException();
                }

                if (await SvirfdException.FromAsync(res, "delta poll", ct) is { } refused)
                {
                    throw refused;
                }

                KeyAccepted();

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
                // codeql[cs/empty-catch-block]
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
                // codeql[cs/empty-catch-block]
                catch (OperationCanceledException)
                {
                }
            }

            await SaveCacheAsync(true, CancellationToken.None); // the last state, so the next start resumes from here
            stopping.Dispose();
        }
    }
}