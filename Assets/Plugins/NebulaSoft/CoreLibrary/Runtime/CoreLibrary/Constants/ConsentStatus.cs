using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NebulaSoft.CoreLibrary
{
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.CoreLibrary", "VoxelBusters.CoreLibrary", "ConsentStatus")]
    public enum ConsentStatus
    {
        NotDetermined = 0,

        Denied,

        Authorized,
    }
}