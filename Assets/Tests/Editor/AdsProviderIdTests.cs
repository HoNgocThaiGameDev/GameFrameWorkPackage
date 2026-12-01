using NUnit.Framework;
using UnityEngine;

namespace NebulaSoft.Tests
{
    public sealed class AdsProviderIdTests
    {
        [Test]
        public void BannerLayout_KeepsProviderIdsOutsideTheLegacyEnum()
        {
            var custom = new BannerLayoutInfo(AdProvider.Applovin, true, new Vector2Int(320, 50), 0, "MaxSdk");
            Assert.That(custom.ProviderId, Is.EqualTo("MaxSdk"));
            Assert.That(custom.Provider, Is.EqualTo(AdProvider.Applovin));

            var legacy = new BannerLayoutInfo(AdProvider.AdMob, true, new Vector2Int(320, 50), 0);
            Assert.That(legacy.ProviderId, Is.EqualTo("AdMob"));

            Assert.That(BannerLayoutInfo.Hidden.ProviderId, Is.Null);
            Assert.That(new BannerLayoutInfo(AdProvider.AdMob, false, Vector2Int.zero, 0, "AdMob").ProviderId, Is.Null);
        }

        [Test]
        public void ActiveProviderId_IsNullBeforeConfiguration()
        {
            AdsManager.Shutdown();
            Assert.That(AdsManager.ActiveProviderId, Is.Null);
        }

        [Test]
        public void DefineAttribute_LivesInFoundation_SoSdkAssembliesCanDeclareDefines()
        {
            Assert.That(typeof(DefineAttribute).Assembly.GetName().Name, Is.EqualTo("NebulaSoft.Foundation"));
        }
    }
}
