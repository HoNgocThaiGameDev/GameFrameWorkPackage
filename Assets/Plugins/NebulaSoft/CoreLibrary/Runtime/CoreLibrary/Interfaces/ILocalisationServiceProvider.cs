using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NebulaSoft.CoreLibrary
{
    public interface ILocalisationServiceProvider
    {
        string GetLocalisedString(string key, string defaultValue);
    }
}