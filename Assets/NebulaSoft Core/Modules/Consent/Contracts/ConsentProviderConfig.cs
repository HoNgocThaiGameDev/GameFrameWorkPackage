using UnityEngine;

namespace NebulaSoft
{
    /// <summary>
    /// Selects and configures a consent provider. Create one subclass per CMP and assign its asset to
    /// a <c>ConsentTaskBehavior</c> on the SDKs prefab. Adding a CMP needs no change to the core.
    /// </summary>
    public abstract class ConsentProviderConfig : ScriptableObject
    {
        public abstract IConsentProvider CreateProvider();
    }
}
