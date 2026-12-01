using System.Collections.Generic;
using UnityEngine;

namespace NebulaSoft.Ads
{
    /// <summary>The composition root calls this factory. Runtime only receives IAdsProvider.</summary>
    public abstract class AdsProviderConfig : ScriptableObject
    {
        public abstract IAdsProvider CreateProvider();
        public virtual bool RequiresCatalog => true;
        public virtual AdPlacementDefinition[] CreateDefinitions(AdsCatalog catalog) => catalog.CreateDefinitions();
        public virtual IEnumerable<string> ValidateProvider(AdsCatalog catalog) { yield break; }
    }
}
