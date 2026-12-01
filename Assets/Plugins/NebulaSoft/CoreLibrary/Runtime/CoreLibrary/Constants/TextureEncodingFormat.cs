using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NebulaSoft.CoreLibrary
{
    /// <summary>
    /// This enum is used to define the texture encoding technique to be used by the plugin.
    /// </summary>
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.CoreLibrary", "VoxelBusters.CoreLibrary", "TextureEncodingFormat")]
    public enum TextureEncodingFormat
    {
        /// <summary> Encodes the given texture into PNG format.</summary>
        PNG,

        /// <summary> Encodes the given texture into JPEG format.</summary>
        JPG,
    }
}