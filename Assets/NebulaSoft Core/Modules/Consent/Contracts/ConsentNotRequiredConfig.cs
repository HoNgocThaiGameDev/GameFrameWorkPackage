using UnityEngine;

namespace NebulaSoft
{
    [CreateAssetMenu(fileName = "No Consent Provider", menuName = "NebulaSoft/Consent Providers/Not Required")]
    public sealed class ConsentNotRequiredConfig : ConsentProviderConfig
    {
        public override IConsentProvider CreateProvider() => new ConsentNotRequiredProvider();
    }
}
