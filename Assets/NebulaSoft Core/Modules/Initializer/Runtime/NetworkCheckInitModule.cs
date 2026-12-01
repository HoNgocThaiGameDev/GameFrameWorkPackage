using UnityEngine;

namespace NebulaSoft
{
    [RegisterModule("Network Check", false)]
    public class NetworkCheckInitModule : InitModule
    {
        public override string ModuleName => "Network Check";

        [SerializeField] GameObject popupPrefab;
        [Tooltip("Optional HTTPS probe target. Empty uses NetworkConnection.DefaultProbeUrl (or the page origin on WebGL).")]
        [SerializeField] string probeUrl;

        private GameObject popupObject;

        public override void ValidateConfiguration()
        {
            if (!string.IsNullOrWhiteSpace(probeUrl) && !NetworkConnection.IsValidProbeUrl(probeUrl))
                throw new System.InvalidOperationException("Probe URL must be an absolute HTTPS URL.");
        }

        public override void CreateComponent()
        {
            NetworkConnection.SetProbeUrl(probeUrl);

            if (popupPrefab == null)
            {
                Debug.LogWarning("[Network Check] Popup prefab is not assigned; the offline popup is disabled.", this);
                return;
            }

            popupObject = Instantiate(popupPrefab);
            popupObject.name = "[Network Check Popup]";

            NetworkCheckPopup networkCheckPopup = popupObject.GetComponent<NetworkCheckPopup>();
            if (networkCheckPopup == null)
            {
                Debug.LogError("[Network Check] Popup prefab has no NetworkCheckPopup component.", this);
                Destroy(popupObject);
                popupObject = null;
                return;
            }

            networkCheckPopup.Init();
        }

        public override void Shutdown()
        {
            if (popupObject != null) Destroy(popupObject);
            popupObject = null;
        }
    }
}
