using System.Collections;
using UnityEngine;
using System;
using UnityEngine.Networking;

namespace NebulaSoft
{
    public enum NetworkTransportKind
    {
        Unknown,
        WiFi,
        MobileData
    }

    public sealed class NetworkCheckResult
    {
        public bool IsReachable { get; }
        public NetworkReachability Transport { get; }
        public NetworkTransportKind TransportKind { get; }
        public long ResponseCode { get; }
        public bool TimedOut { get; }
        public string Error { get; }

        public NetworkCheckResult(
            bool isReachable,
            NetworkReachability transport,
            long responseCode,
            bool timedOut,
            string error)
        {
            IsReachable = isReachable;
            Transport = transport;
            TransportKind = GetTransportKind(transport);
            ResponseCode = responseCode;
            TimedOut = timedOut;
            Error = error;
        }

        private static NetworkTransportKind GetTransportKind(NetworkReachability transport)
        {
            switch (transport)
            {
                case NetworkReachability.ReachableViaLocalAreaNetwork:
                    return NetworkTransportKind.WiFi;

                case NetworkReachability.ReachableViaCarrierDataNetwork:
                    return NetworkTransportKind.MobileData;

                default:
                    return NetworkTransportKind.Unknown;
            }
        }
    }

    public class NetworkConnection
    {
        /// <summary>Lightweight HTTPS endpoint that answers 204 with an empty body.
        /// Replace it with <see cref="SetProbeUrl"/> for regions or networks that block Google.</summary>
        public const string DefaultProbeUrl = "https://www.gstatic.com/generate_204";

        private static string configuredProbeUrl;

        /// <summary>The probe target every startup/popup/profile check uses. On WebGL, when no
        /// URL has been configured, the page's own origin is probed so CORS cannot block it.</summary>
        public static string ServiceProbeUrl
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return ResolveProbeUrl(configuredProbeUrl, true, Application.absoluteURL);
#else
                return ResolveProbeUrl(configuredProbeUrl, false, null);
#endif
            }
        }

        /// <summary>Overrides the probe target. Only absolute HTTPS URLs are accepted;
        /// null or empty restores the default.</summary>
        public static bool SetProbeUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) { configuredProbeUrl = null; return true; }
            if (!IsValidProbeUrl(url)) return false;
            configuredProbeUrl = url.Trim();
            return true;
        }

        public static bool IsValidProbeUrl(string url)
        {
            return !string.IsNullOrWhiteSpace(url)
                && Uri.TryCreate(url.Trim(), UriKind.Absolute, out Uri uri)
                && uri.Scheme == Uri.UriSchemeHttps
                && uri.UserInfo.Length == 0;
        }

        public static string ResolveProbeUrl(string configured, bool isWebGL, string pageUrl)
        {
            if (!string.IsNullOrWhiteSpace(configured)) return configured;
            if (isWebGL && Uri.TryCreate(pageUrl, UriKind.Absolute, out Uri page) &&
                (page.Scheme == Uri.UriSchemeHttps || page.Scheme == Uri.UriSchemeHttp))
                return page.GetLeftPart(UriPartial.Authority) + "/";
            return DefaultProbeUrl;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => configuredProbeUrl = null;

        private readonly string serverUrl;

        public NetworkConnection(string url)
        {
            serverUrl = url;
        }

        public IEnumerator CheckConnection(Action<bool> onConnectionChecked)
        {
            bool isReachable = false;
            yield return CheckConnectionDetailed(result => isReachable = result.IsReachable);
            onConnectionChecked?.Invoke(isReachable);
        }

        public IEnumerator CheckConnectionDetailed(Action<NetworkCheckResult> onConnectionChecked)
        {
            NetworkReachability transport = Application.internetReachability;
            using (UnityWebRequest request = UnityWebRequest.Head(serverUrl))
            {
                request.timeout = 5;

                yield return request.SendWebRequest();

                string error = request.error;
                bool timedOut = IsTimeoutError(error);
                bool isReachable = IsResponseReachable(request.result, timedOut);
                onConnectionChecked?.Invoke(new NetworkCheckResult(
                    isReachable,
                    transport,
                    request.responseCode,
                    timedOut,
                    error));
            }
        }

        public static bool IsResponseReachable(UnityWebRequest.Result result)
        {
            return result != UnityWebRequest.Result.ConnectionError
                && result != UnityWebRequest.Result.DataProcessingError;
        }

        public static bool IsResponseReachable(UnityWebRequest.Result result, bool timedOut)
        {
            return !timedOut && IsResponseReachable(result);
        }

        public static bool IsTimeoutError(string error)
        {
            return !string.IsNullOrEmpty(error)
                && error.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0;
        }

    }
}
