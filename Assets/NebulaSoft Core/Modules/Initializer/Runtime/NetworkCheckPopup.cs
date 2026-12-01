using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace NebulaSoft
{
    [RequireComponent(typeof(Canvas))]
    public class NetworkCheckPopup : MonoBehaviour
    {
        // Probing costs data and battery, so a device that reports a transport is
        // re-verified less often than one that reports no transport at all.
        private const float OFFLINE_POLL_SECONDS = 5.0f;
        private const float ONLINE_POLL_SECONDS = 30.0f;

        [SerializeField] Button retryButton;
        [SerializeField] GameObject textObject;
        [SerializeField] GameObject loadingObject;

        private Canvas canvas;

        private Coroutine checkCoroutine;
        private NetworkConnection networkConnection;

        private bool isLoading;
        private bool pausedTime;
        private float storedTimeScale = 1.0f;

        public bool IsShown => canvas != null && canvas.enabled;

        public void Init()
        {
            canvas = GetComponent<Canvas>();
            canvas.enabled = false;

            DontDestroyOnLoad(gameObject);

            ResetContent();

            CanvasScaler canvasScaler = GetComponent<CanvasScaler>();
            if (canvasScaler != null) canvasScaler.MatchSize();

            retryButton.onClick.AddListener(OnRetryButtonClicked);
            UIAudioFeedback.RegisterButton(retryButton);
            UIHapticFeedback.RegisterButton(retryButton);

            networkConnection = new NetworkConnection(NetworkConnection.ServiceProbeUrl);

            checkCoroutine = StartCoroutine(CheckCoroutine());
        }

        private IEnumerator CheckCoroutine()
        {
            while (true)
            {
                bool hasTransport = Application.internetReachability != NetworkReachability.NotReachable;
                yield return new WaitForSecondsRealtime(hasTransport ? ONLINE_POLL_SECONDS : OFFLINE_POLL_SECONDS);

                bool isConnected = false;
                // No transport means no route at all; skip the request that is certain to fail.
                if (Application.internetReachability != NetworkReachability.NotReachable)
                    yield return networkConnection.CheckConnection(state => isConnected = state);

                if (!isConnected)
                {
                    Show();
                    while (IsShown) yield return null;
                }
            }
        }

        private void Show()
        {
            ResetContent();
            canvas.enabled = true;

            storedTimeScale = Time.timeScale;
            Time.timeScale = 0;
            pausedTime = true;
        }

        private void Hide()
        {
            canvas.enabled = false;
            ResetContent();
            RestoreTimeScale();
        }

        private void RestoreTimeScale()
        {
            if (!pausedTime) return;
            pausedTime = false;
            // Only undo our own pause: if something else changed timeScale while the
            // popup was open, that newer value wins.
            if (Mathf.Approximately(Time.timeScale, 0f)) Time.timeScale = storedTimeScale;
        }

        private void ResetContent()
        {
            isLoading = false;
            if (textObject != null) textObject.SetActive(true);
            if (loadingObject != null) loadingObject.SetActive(false);
        }

        private void OnRetryButtonClicked()
        {
            if (isLoading) return;

            StartCoroutine(RetryCoroutine());
        }

        private IEnumerator RetryCoroutine()
        {
            isLoading = true;

            textObject.SetActive(false);
            loadingObject.SetActive(true);

            bool isConnected = false;
            yield return networkConnection.CheckConnection(state => isConnected = state);

            if (isConnected) Hide();
            else ResetContent();
        }

        private void OnDestroy()
        {
            if (checkCoroutine != null) StopCoroutine(checkCoroutine);
            if (retryButton != null) retryButton.onClick.RemoveListener(OnRetryButtonClicked);
            RestoreTimeScale();
        }
    }
}
