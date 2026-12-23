using Grpc.Core;
using Grpc.Net.Client;
using Sc.Game.Telemetry.V1;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MobiFlight.StarCitizen
{
    /// <summary>
    /// Connects to the telemetry service of a running Star Citizen client and keeps
    /// the latest telemetry frame for the output configs.
    /// </summary>
    /// <remarks>
    /// The game streams a complete frame about 20 times per second over a local gRPC API.
    /// The cache only reads the stream; it never sends game actions.
    ///
    /// The player has to turn the service on in the game (Options, tab "Comms, FOIP, VR &amp;
    /// Head Tracking", "Game Telemetry") and copy the passphrase shown there into the
    /// MobiFlight settings.
    /// </remarks>
    public class StarCitizenCache : StarCitizenCacheInterface
    {
        public const string VehicleNamePath = "vehicle.state.name";

        public event EventHandler Closed;
        public event EventHandler Connected;
        public event EventHandler ConnectionLost;
        public event EventHandler<string> AircraftChanged;
        public event EventHandler ActionDefinitionsChanged;

        // the game limits a hold to 10 seconds
        public const uint MaxHoldMs = 10000;

        private readonly object connectionLock = new object();
        private readonly StarCitizenFieldResolver resolver = new StarCitizenFieldResolver(TelemetryStreamResponse.Descriptor);

        // paths that were already reported as unknown, so the log shows each only once
        private readonly ConcurrentDictionary<string, bool> reportedPaths = new ConcurrentDictionary<string, bool>();

        private volatile TelemetryStreamResponse latestFrame;
        private volatile bool connected;

        private CancellationTokenSource cancellation;
        private Task worker;
        private SynchronizationContext eventContext;
        private string vehicleName = "";
        private string lastFailure = "";

        // set while a stream is open, so actions can use the same connection
        private volatile GameTelemetryService.GameTelemetryServiceClient activeClient;
        private volatile Metadata activeHeaders;
        private volatile IList<StarCitizenActionDefinition> actionDefinitions = new List<StarCitizenActionDefinition>();
        private string lastActionFailure = "";

        public bool IsConnected()
        {
            return connected;
        }

        /// <summary>
        /// Starts a connection attempt in the background. The Connected event follows
        /// with the first frame the game sends.
        /// </summary>
        /// <returns>true if an attempt is running, false if the settings are incomplete.</returns>
        public bool Connect()
        {
            lock (connectionLock)
            {
                if (worker != null && !worker.IsCompleted) return true;

                var passphrase = Properties.Settings.Default.StarCitizenPassphrase;
                if (string.IsNullOrWhiteSpace(passphrase))
                {
                    ReportFailure("Star Citizen: no passphrase set. Copy it from the game options into the MobiFlight settings.", LogSeverity.Warn);
                    return false;
                }

                var host = Properties.Settings.Default.StarCitizenHost;
                if (string.IsNullOrWhiteSpace(host)) host = "127.0.0.1";
                var port = Properties.Settings.Default.StarCitizenPort;

                // The stream is read on a worker thread. The events are raised
                // on the thread that asked for the connection, like the other sim caches do.
                eventContext = SynchronizationContext.Current;

                cancellation = new CancellationTokenSource();
                var token = cancellation.Token;
                var address = $"http://{host.Trim()}:{port}";

                worker = Task.Run(() => ReadStreamAsync(address, passphrase.Trim(), token));
                return true;
            }
        }

        public bool Disconnect()
        {
            CancellationTokenSource toCancel;

            lock (connectionLock)
            {
                toCancel = cancellation;
                cancellation = null;
                // Disconnect() is also how changed settings take effect: the next
                // attempt reports its outcome again, even if the reason is the same.
                lastFailure = "";
            }

            if (toCancel == null) return connected;

            // The worker raises Closed once the stream has ended.
            toCancel.Cancel();
            return connected;
        }

        public void Clear()
        {
            reportedPaths.Clear();
        }

        public object ReadField(string path)
        {
            var value = resolver.Read(latestFrame, path);
            if (value != null) return value;

            if (reportedPaths.TryAdd(path ?? "", true))
            {
                Log.Instance.log($"Star Citizen: unknown telemetry field \"{path}\".", LogSeverity.Error);
            }

            return 0d;
        }

        public IList<StarCitizenFieldDefinition> GetFieldDefinitions()
        {
            return resolver.ListFields();
        }

        private async Task ReadStreamAsync(string address, string passphrase, CancellationToken token)
        {
            var failure = "";
            var failureSeverity = LogSeverity.Debug;

            try
            {
                using (var channel = GrpcChannel.ForAddress(address))
                {
                    var client = new GameTelemetryService.GameTelemetryServiceClient(channel);
                    var headers = new Metadata { { "authorization", "Bearer " + passphrase } };
                    activeClient = client;
                    activeHeaders = headers;

                    using (var call = client.TelemetryStream(new TelemetryStreamRequest(), headers, cancellationToken: token))
                    {
                        var stream = call.ResponseStream;
                        while (await stream.MoveNext(token).ConfigureAwait(false))
                        {
                            OnFrame(stream.Current);
                        }
                    }
                }

                failure = "Star Citizen closed the telemetry stream.";
                failureSeverity = LogSeverity.Warn;
            }
            catch (OperationCanceledException)
            {
                // Disconnect() was called
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.Cancelled && token.IsCancellationRequested)
            {
                // Disconnect() was called
            }
            catch (RpcException ex)
            {
                failure = DescribeFailure(ex, out failureSeverity);
            }
            catch (Exception ex)
            {
                failure = $"Star Citizen: telemetry connection failed: {ex.Message}";
                failureSeverity = LogSeverity.Error;
            }

            OnStreamEnded(token.IsCancellationRequested, failure, failureSeverity);
        }

        private void OnFrame(TelemetryStreamResponse frame)
        {
            latestFrame = frame;

            if (!connected)
            {
                connected = true;
                lastFailure = "";
                Raise(() => Connected?.Invoke(this, EventArgs.Empty));
                RefreshActionDefinitions();
            }

            // The ship takes the role the aircraft has in the flight sims.
            // Leaving the seat sends no name; the last ship stays until another one is entered.
            var name = resolver.Read(frame, VehicleNamePath) as string ?? "";
            if (name.Length == 0 || name == vehicleName) return;

            vehicleName = name;
            Raise(() => AircraftChanged?.Invoke(this, name));
        }

        private void OnStreamEnded(bool closedByUs, string failure, LogSeverity failureSeverity)
        {
            var wasConnected = connected;

            connected = false;
            latestFrame = null;
            vehicleName = "";
            activeClient = null;
            activeHeaders = null;

            if (closedByUs)
            {
                if (wasConnected) Raise(() => Closed?.Invoke(this, EventArgs.Empty));
                return;
            }

            if (!string.IsNullOrEmpty(failure))
            {
                // a lost connection is always worth a line, a failed attempt only when the reason changes
                if (wasConnected) Log.Instance.log(failure, LogSeverity.Warn);
                else ReportFailure(failure, failureSeverity);
            }

            if (wasConnected) Raise(() => ConnectionLost?.Invoke(this, EventArgs.Empty));
        }

        public IList<StarCitizenActionDefinition> GetActionDefinitions()
        {
            return actionDefinitions;
        }

        public void RefreshActionDefinitions()
        {
            var client = activeClient;
            var headers = activeHeaders;
            if (client == null || headers == null) return;

            Task.Run(async () =>
            {
                List<StarCitizenActionDefinition> list;
                try
                {
                    var response = await client.ListTriggerableActionsAsync(new ListTriggerableActionsRequest(), headers).ResponseAsync.ConfigureAwait(false);
                    list = response.Actions
                        .Select(a => new StarCitizenActionDefinition { Name = a.ActionName, Category = a.Category, Holdable = a.Holdable })
                        .OrderBy(a => a.Category, StringComparer.Ordinal)
                        .ThenBy(a => a.Name, StringComparer.Ordinal)
                        .ToList();
                }
                catch (Exception ex)
                {
                    Log.Instance.log($"Star Citizen: could not read the list of game actions: {ex.Message}", LogSeverity.Warn);
                    list = new List<StarCitizenActionDefinition>();
                }

                if (list.Count == 0)
                {
                    Log.Instance.log("Star Citizen: the game offers no actions. Is \"Game Telemetry Actions\" turned on in the game options?", LogSeverity.Info);
                }
                else
                {
                    Log.Instance.log($"Star Citizen: the game offers {list.Count} actions.", LogSeverity.Debug);
                }

                actionDefinitions = list;
                Raise(() => ActionDefinitionsChanged?.Invoke(this, EventArgs.Empty));
            });
        }

        public void TriggerAction(string actionName, uint holdMs)
        {
            if (string.IsNullOrWhiteSpace(actionName)) return;

            var client = activeClient;
            var headers = activeHeaders;
            if (client == null || headers == null || !connected)
            {
                Log.Instance.log($"Star Citizen: action \"{actionName}\" not sent, not connected to the game.", LogSeverity.Debug);
                return;
            }

            var request = new TriggerGameActionRequest { ActionName = actionName.Trim() };
            if (holdMs > 0) request.HoldMs = Math.Min(holdMs, MaxHoldMs);

            Task.Run(async () =>
            {
                try
                {
                    var response = await client.TriggerGameActionAsync(request, headers).ResponseAsync.ConfigureAwait(false);
                    ReportActionResult(request.ActionName, response.Status, response.Message);
                }
                catch (Exception ex)
                {
                    ReportActionFailure($"Star Citizen: action \"{request.ActionName}\" failed: {ex.Message}", LogSeverity.Warn);
                }
            });
        }

        private void ReportActionResult(string actionName, TriggerGameActionStatus status, string message)
        {
            var detail = string.IsNullOrWhiteSpace(message) ? "" : $" ({message})";

            switch (status)
            {
                case TriggerGameActionStatus.Ok:
                    lastActionFailure = "";
                    Log.Instance.log($"Star Citizen: action \"{actionName}\" sent.", LogSeverity.Debug);
                    break;

                case TriggerGameActionStatus.UnknownAction:
                    ReportActionFailure($"Star Citizen: the game does not know the action \"{actionName}\"{detail}. Is \"Game Telemetry Actions\" turned on?", LogSeverity.Warn);
                    break;

                case TriggerGameActionStatus.RateLimited:
                    // happens when a switch bounces, the game allows the same action every 200 ms
                    Log.Instance.log($"Star Citizen: action \"{actionName}\" ignored by the game, triggered too quickly{detail}.", LogSeverity.Debug);
                    break;

                case TriggerGameActionStatus.Filtered:
                case TriggerGameActionStatus.MapInactive:
                    Log.Instance.log($"Star Citizen: action \"{actionName}\" not available right now ({status}){detail}.", LogSeverity.Info);
                    break;

                case TriggerGameActionStatus.HoldNotAllowed:
                    ReportActionFailure($"Star Citizen: action \"{actionName}\" cannot be held, set the hold time to 0{detail}.", LogSeverity.Warn);
                    break;

                default:
                    ReportActionFailure($"Star Citizen: action \"{actionName}\" failed ({status}){detail}.", LogSeverity.Warn);
                    break;
            }
        }

        /// <summary>
        /// A switch can trigger the same failing action many times. The same reason is logged only once in a row.
        /// </summary>
        private void ReportActionFailure(string message, LogSeverity severity)
        {
            if (message == lastActionFailure) return;
            lastActionFailure = message;
            Log.Instance.log(message, severity);
        }

        private static string DescribeFailure(RpcException ex, out LogSeverity severity)
        {
            switch (ex.StatusCode)
            {
                case StatusCode.Unauthenticated:
                    severity = LogSeverity.Error;
                    return "Star Citizen: the passphrase was rejected. Copy the current one from the game options into the MobiFlight settings.";

                case StatusCode.ResourceExhausted:
                    severity = LogSeverity.Warn;
                    return "Star Citizen: too many attempts with a wrong passphrase, the game blocks calls for a moment.";

                case StatusCode.Unavailable:
                    // the usual state while the game is not running or telemetry is turned off
                    severity = LogSeverity.Debug;
                    return "Star Citizen: telemetry service not reachable. Is the game running and \"Game Telemetry\" turned on?";

                default:
                    severity = LogSeverity.Warn;
                    return $"Star Citizen: telemetry stream failed ({ex.StatusCode}): {ex.Status.Detail}";
            }
        }

        /// <summary>
        /// Connection attempts repeat every few seconds. The same reason is logged only once in a row.
        /// </summary>
        private void ReportFailure(string message, LogSeverity severity)
        {
            if (message == lastFailure) return;
            lastFailure = message;
            Log.Instance.log(message, severity);
        }

        private void Raise(Action raiseEvent)
        {
            var context = eventContext;
            if (context == null)
            {
                raiseEvent();
                return;
            }

            context.Post(_ => raiseEvent(), null);
        }
    }
}
