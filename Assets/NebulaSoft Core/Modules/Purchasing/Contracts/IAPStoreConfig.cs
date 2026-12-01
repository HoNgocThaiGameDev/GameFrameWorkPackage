using System.Collections.Generic;
using UnityEngine;

namespace NebulaSoft
{
    /// <summary>
    /// Selects and configures a store adapter. Create one subclass per SDK in that SDK's own
    /// assembly, then assign its asset to <c>IAPSettings.StoreConfig</c>. Adding an SDK needs no
    /// change to the framework core.
    /// </summary>
    public abstract class IAPStoreConfig : ScriptableObject
    {
        /// <summary>Creates a new adapter. Called again for every reconnect attempt.</summary>
        public abstract IIAPStore CreateStore();

        /// <summary>Configuration problems shown before the store starts. Empty when valid.</summary>
        public virtual IReadOnlyList<string> Validate() => System.Array.Empty<string>();
    }
}
