using UnityEngine;
using System.Collections;
using NebulaSoft.AdsKit.Adapters;
using NebulaSoft.CoreLibrary;

namespace NebulaSoft.AdsKit
{
    /// <summary>
    /// The interstitial ad content object.
    /// </summary>
    [IncludeInDocs]
    public class InterstitialAdContent : AdContent
    {
        #region Constructors

        internal InterstitialAdContent(string placement,
                                       AdsManagerImpl manager = null,
                                       AdNetworkAdapter provider = null)
            : base(AdType.Interstitial, placement, manager, provider)
        { }

        #endregion

        #region Create methods

        public static InterstitialAdContent Create(string placement)
        {
            return new InterstitialAdContent(placement);
        }

        #endregion
    }
}