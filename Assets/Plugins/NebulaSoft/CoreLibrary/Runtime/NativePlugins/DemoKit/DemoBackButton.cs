using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace NebulaSoft.CoreLibrary.NativePlugins.DemoKit
{
	[RequireComponent(typeof(Button))]
	[UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.CoreLibrary.NativePlugins.DemoKit", "VoxelBusters.CoreLibrary.NativePlugins", "DemoBackButton")]
	public class DemoBackButton : MonoBehaviour 
	{
		#region Unity methods

		private void Awake()
		{
			// set button
			GetComponent<Button>().onClick.AddListener(() => SceneManager.LoadScene("DemoMenu"));
		}

		#endregion
	}
}
