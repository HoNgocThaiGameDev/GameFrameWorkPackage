using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NebulaSoft.CoreLibrary.NativePlugins.UnityUI
{
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.CoreLibrary.NativePlugins.UnityUI", "VoxelBusters.CoreLibrary.NativePlugins", "UnityUIRenderer")]
    public class UnityUIRenderer : MonoBehaviour
    {
        #region Fields

        [SerializeField]
        private     int         m_displayOrder;

        #endregion

        #region Static properties

        public static UnityUIRenderer ActiveRenderer { get; set; }

        #endregion

        #region Properties

        public int DisplayOrder
        {
            get => m_displayOrder;
            set => m_displayOrder = value;
        }

        #endregion
    }
}