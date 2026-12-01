using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NebulaSoft.CoreLibrary
{
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.CoreLibrary", "VoxelBusters.CoreLibrary", "SettingsObject")]
    public class SettingsObject : ScriptableObject
    {
        #region Events

        public event Callback OnSettingsUpdated;

        #endregion

        #region Base methods

        protected virtual void OnValidate()
        {
            OnSettingsUpdated?.Invoke();
        }

        #endregion

        #region Private methods

        protected virtual void UpdateLoggerSettings() { }

        internal virtual void OnEditorReload()
        {
        }

        #endregion
    }
}