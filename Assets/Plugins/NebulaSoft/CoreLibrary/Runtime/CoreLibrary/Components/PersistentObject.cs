using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NebulaSoft.CoreLibrary
{
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.CoreLibrary", "VoxelBusters.CoreLibrary", "PersistentObject")]
    public class PersistentObject : MonoBehaviour 
    {
        #region Unity methods

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        #endregion
    }
}