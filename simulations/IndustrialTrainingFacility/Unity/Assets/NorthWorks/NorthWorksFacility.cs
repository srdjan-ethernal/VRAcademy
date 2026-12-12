using System;
using UnityEngine;

namespace VRAcademy.Environment
{
    [DisallowMultipleComponent]
    public sealed class NorthWorksFacility : MonoBehaviour
    {
        [Serializable]
        public struct Station
        {
            public string CourseCode;
            public Transform Spawn;
            public Transform Zone;
        }

        public Station[] Stations = Array.Empty<Station>();
        public GameObject FullEnvelope;

        public void SetEnclosed(bool enclosed) => FullEnvelope.SetActive(enclosed);

        public bool TryGetStation(string courseCode, out Station station)
        {
            foreach (var item in Stations)
                if (string.Equals(item.CourseCode, courseCode, StringComparison.OrdinalIgnoreCase))
                {
                    station = item;
                    return true;
                }
            station = default;
            return false;
        }
    }
}
