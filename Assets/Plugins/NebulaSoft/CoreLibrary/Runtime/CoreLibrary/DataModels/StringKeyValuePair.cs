using System;

namespace NebulaSoft.CoreLibrary
{
    [Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.CoreLibrary", "VoxelBusters.CoreLibrary", "StringKeyValuePair")]
    public class StringKeyValuePair : SerializableKeyValuePair<string, string>
    {
        #region Constructors

        public StringKeyValuePair(string key = null, string value = null)
            : base(key, value)
        { }

        #endregion
    }
}