using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using NebulaSoft.CoreLibrary.NativePlugins.DemoKit;

namespace NebulaSoft.AdsKit.Demo
{
	[UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.AdsKit.Demo", "Assembly-CSharp-firstpass", "AdsKitDemoActionType")]
	public enum AdsKitDemoActionType
	{
		RegisterListener = 1,
		UnregisterListener,
		ConsentFormProviderAvailable,
		Initialise,
		LoadAd,
		ShowAd,
		HideAd,
		AdPlacementState,
		ShowAdMobAdDebugger,
		ShowAppLovinAdDebugger,
		ShowLevelPlayAdDebugger
	}

	[UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.AdsKit.Demo", "Assembly-CSharp-firstpass", "AdsKitDemoAction")]
	public class AdsKitDemoAction : DemoActionBehaviour<AdsKitDemoActionType> 
	{ }
}