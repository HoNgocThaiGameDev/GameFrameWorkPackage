using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NebulaSoft.CoreLibrary.NativePlugins
{
    [Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "VoxelBusters.CoreLibrary.NativePlugins", "VoxelBusters.CoreLibrary.NativePlugins", "LocationCoordinate")]
    public struct LocationCoordinate 
    {
        #region Fields

        [SerializeField]
        private     double              m_latitude;
        
        [SerializeField]
        private     double              m_longitude;

        #endregion

        #region Properties

        /// <summary>
        /// The latitude in degrees.
        /// </summary>
        public double Latitude
        {
            get => m_latitude;
            set => m_latitude = value;
        }

        /// <summary>
        /// The longitude in degrees.
        /// </summary>
        public double Longitude
        {
            get => m_longitude;
            set => m_longitude = value;
        }

        #endregion
    }
}