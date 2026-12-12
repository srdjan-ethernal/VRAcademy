using UnityEngine;

namespace VRAcademy.Environment
{
    // Optional inspection camera for the sample scene; never attached to the training prefab.
    [RequireComponent(typeof(Camera))]
    public sealed class NorthWorksReview : MonoBehaviour
    {
        public NorthWorksFacility Facility;
        static readonly string[] Labels = {"Overview","Heights","Forklift","Vessel","Gas"};
        Camera view;
        Vector3 origin, focus;
        Quaternion home;
        float overviewSize, yaw, pitch, range;
        int active;
        bool indoors;

        void Awake()
        {
            view = GetComponent<Camera>();
            origin = transform.position;
            home = transform.rotation;
            overviewSize = view.orthographicSize;
        }

        void Select(int index, bool inside)
        {
            active = index;
            indoors = index > 0 && inside;
            Facility.SetEnclosed(indoors);
            view.orthographic = index == 0;
            if (index == 0)
            {
                transform.SetPositionAndRotation(origin,home);
                view.orthographicSize = overviewSize;
                return;
            }
            var station = Facility.Stations[index-1];
            if (indoors)
            {
                transform.position = station.Spawn.position+Vector3.up*1.60f;
                transform.rotation = station.Spawn.rotation;
                pitch = 0; yaw = transform.eulerAngles.y;
            }
            else
            {
                focus = station.Zone.position+Vector3.up*1.4f;
                pitch = 26; yaw = home.eulerAngles.y; range = index==1 ? 11.5f : 9;
                MoveView();
            }
        }

        void MoveView()
        {
            var rotation = Quaternion.Euler(pitch,yaw,0);
            transform.rotation = rotation;
            if (!indoors) transform.position = focus-rotation*Vector3.forward*range;
        }

        void OnGUI()
        {
            if (!Facility) return;
            GUILayout.BeginArea(new Rect(12,12,Mathf.Max(150,Mathf.Min(490,Screen.width-24)),80));
            var next = GUILayout.Toolbar(active,Labels);
            if (next != active) Select(next, indoors);
            if (active > 0)
            {
                bool inside = GUILayout.Toggle(indoors,"Interior view");
                if (inside != indoors) Select(active,inside);
            }
            GUILayout.EndArea();
            var e = Event.current;
            if (active == 0 || e.mousePosition.y < 90) return;
            if (e.type == EventType.MouseDrag && e.button == 0)
            {
                yaw += e.delta.x*.37f;
                pitch = Mathf.Clamp(pitch-e.delta.y*.27f,indoors ? -70 : 4,72);
                MoveView();
                e.Use();
            }
            if (!indoors && e.type == EventType.ScrollWheel)
            {
                range=Mathf.Clamp(range+e.delta.y*.35f,2,18);
                MoveView();
                e.Use();
            }
        }
    }
}
