using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NebulaSoft.CoreLibrary
{
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.CoreLibrary", "VoxelBusters.CoreLibrary", "AsyncOperationStatus")]
    public enum AsyncOperationStatus
    {
        NotStarted = 0,

        InProgress,

        Succeeded,

        Failed,
    }
}