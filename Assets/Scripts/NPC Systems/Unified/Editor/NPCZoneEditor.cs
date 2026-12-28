using UnityEditor;
using UnityEngine;

namespace NPC_Systems.EditorTools
{
    /// <summary>
    /// Scene-view polygon editor for <see cref="NPCZone"/>.
    ///
    /// Select a zone, click "Edit Polygon" in the inspector, then:
    ///   Shift + Left Click : add a point on the ground plane
    ///   Drag a point       : move it
    ///   Delete / Backspace : remove the last dragged point
    ///   Right Click        : finish editing
    /// </summary>
    [CustomEditor(typeof(NPCZone), true)]
    public class NPCZoneEditor : UnityEditor.Editor
    {
        NPCZone zone;
        bool editing;
        int selectedPoint = -1;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            zone = (NPCZone)target;

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(
                "Circle mode uses Radius. Polygon mode activates at 3+ points.\n" +
                "Click 'Edit Polygon' then use the Scene view to draw the outline.",
                MessageType.Info);

            EditorGUILayout.LabelField($"Polygon Points: {zone.PointCount} {(zone.IsPolygon ? "(polygon mode)" : "(circle mode)")}");

            if (GUILayout.Button(editing ? "Stop Editing Polygon" : "Edit Polygon"))
            {
                editing = !editing;
                SceneView.RepaintAll();
            }

            if (zone.IsPolygon && GUILayout.Button("Clear Polygon (back to circle)"))
            {
                Undo.RecordObject(zone, "Clear NPCZone Polygon");
                zone.Polygon.Clear();
                EditorUtility.SetDirty(zone);
            }
        }

        void OnSceneGUI()
        {
            if (!editing)
                return;

            zone = (NPCZone)target;
            Transform t = zone.transform;

            Handles.color = new Color(0.2f, 0.9f, 1f, 0.9f);
            Handles.Label(t.position + Vector3.up * 1.5f,
                "Shift+Click: add point | Drag: move | Del: remove | Right-click: done");

            int count = zone.Polygon.Count;

            // draw outline
            if (count >= 2)
            {
                for (int i = 0; i < count; i++)
                {
                    Vector3 a = t.TransformPoint(zone.Polygon[i]);
                    Vector3 b = t.TransformPoint(zone.Polygon[(i + 1) % count]);
                    Handles.DrawLine(a, b, 3f);
                }
            }

            // point handles
            for (int i = 0; i < count; i++)
            {
                Vector3 world = t.TransformPoint(zone.Polygon[i]);
                float size = HandleUtility.GetHandleSize(world) * 0.25f;

                EditorGUI.BeginChangeCheck();
                Vector3 newWorld = Handles.FreeMoveHandle(world, size, Vector3.zero, Handles.DotHandleCap);

                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(zone, "Move NPCZone Point");
                    Vector3 local = t.InverseTransformPoint(newWorld);
                    local.y = 0f;
                    zone.Polygon[i] = local;
                    selectedPoint = i;
                    EditorUtility.SetDirty(zone);
                }
            }

            // delete selected point
            if (selectedPoint >= 0 && selectedPoint < zone.Polygon.Count &&
                Event.current.type == EventType.KeyDown &&
                (Event.current.keyCode == KeyCode.Delete || Event.current.keyCode == KeyCode.Backspace))
            {
                Undo.RecordObject(zone, "Remove NPCZone Point");
                zone.Polygon.RemoveAt(selectedPoint);
                selectedPoint = -1;
                EditorUtility.SetDirty(zone);
                Event.current.Use();
            }

            // add point: shift + left click on the ground plane
            if (Event.current.type == EventType.MouseDown &&
                Event.current.button == 0 && Event.current.shift)
            {
                Ray ray = HandleUtility.GUIPointToWorldRay(Event.current.mousePosition);
                Plane plane = new Plane(Vector3.up, t.position);

                if (plane.Raycast(ray, out float enter))
                {
                    Vector3 local = t.InverseTransformPoint(ray.GetPoint(enter));
                    local.y = 0f;

                    Undo.RecordObject(zone, "Add NPCZone Point");
                    zone.Polygon.Add(local);
                    selectedPoint = zone.Polygon.Count - 1;
                    EditorUtility.SetDirty(zone);
                    Event.current.Use();
                }
            }

            // right click finishes editing
            if (Event.current.type == EventType.MouseDown && Event.current.button == 1)
            {
                editing = false;
                SceneView.RepaintAll();
                Event.current.Use();
            }
        }
    }
}
