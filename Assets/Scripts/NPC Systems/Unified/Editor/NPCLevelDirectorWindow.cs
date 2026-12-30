using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using NPC_Systems;

namespace NPC_Systems.EditorTools
{
    /// <summary>
    /// NPC Traffic Builder — a simple visual editor for NPC flow.
    ///
    /// Pick an item from the palette, click the map to place it, then click a
    /// placed item to edit it. Three types:
    ///  - Path: NPCs walk start→end, despawn, loop
    ///  - Idle Point: NPCs walk here and stay
    ///  - Formation: NPCs arrange into a line/circle
    ///  - NPC: place actual prefab instances from a folder
    ///
    /// Menu: Window → NPC Traffic Builder
    /// </summary>
    public class NPCLevelDirectorWindow : EditorWindow
    {
        const float PaletteWidth = 200f;

        enum PlacementTool { None, Path, IdlePoint, Formation, NPC, PathCurvePoint, Zone }
        enum MapSelectionType { None, Path, IdlePoint, Formation, NPC, CurvePoint, Zone }

        class MapSelection
        {
            public MapSelectionType Type;
            public Object Target;
        }

        Vector2 detailScroll;

        Rect mapRect;
        Vector3 mapCenter;
        float mapSize = 30f;
        bool mapFrameAll = true;
        bool showPaths = true, showIdlePoints = true, showFormations = true, showNPCs = true, showZones = true;

        PlacementTool tool = PlacementTool.None;
        GameObject npcPrefab;
        DefaultAsset npcPrefabFolder;
        readonly List<GameObject> npcPrefabs = new List<GameObject>();
        readonly Dictionary<GameObject, Texture> npcPrefabPreviews = new Dictionary<GameObject, Texture>();
        Vector2 npcPrefabScroll;
        FormationMarker.FormationType newFormationType = FormationMarker.FormationType.Line;
        float newFormationSpacing = 1.5f;
        float newFormationRadius = 3f;

        MapSelection selection = new MapSelection { Type = MapSelectionType.None };
        bool mapPanning;
        Vector2 mapLastMouse;
        Transform dragTransform;
        Vector3 dragGrabOffset;
        bool dragUndoRecorded;

        // scene caches
        List<TrafficPath> paths = new List<TrafficPath>();
        List<IdlePointMarker> idlePoints = new List<IdlePointMarker>();
        List<FormationMarker> formations = new List<FormationMarker>();
        List<NPCZone> zones = new List<NPCZone>();
        List<NonPC> npcs = new List<NonPC>();

        [MenuItem("Window/NPC Traffic Builder")]
        static void Open()
        {
            NPCLevelDirectorWindow w = GetWindow<NPCLevelDirectorWindow>("NPC Traffic Builder");
            w.minSize = new Vector2(700, 620);
            w.Show();
        }

        void OnEnable()
        {
            mapFrameAll = true;
        }

        void OnGUI()
        {
            if (Event.current.type == EventType.Layout)
                RefreshSceneObjects();

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("NPC Traffic Builder", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(
                Application.isPlaying
                    ? "PLAY MODE — NPCs are active"
                    : "EDIT MODE — build paths, idle points, formations, place NPCs",
                EditorStyles.miniLabel);

            DrawBuilderTab();
        }

        #region Scene cache

        void RefreshSceneObjects()
        {
            paths = new List<TrafficPath>(FindObjectsByType<TrafficPath>(FindObjectsSortMode.None));
            idlePoints = new List<IdlePointMarker>(FindObjectsByType<IdlePointMarker>(FindObjectsSortMode.None));
            formations = new List<FormationMarker>(FindObjectsByType<FormationMarker>(FindObjectsSortMode.None));
            zones = new List<NPCZone>(FindObjectsByType<NPCZone>(FindObjectsSortMode.None));
            npcs = new List<NonPC>(FindObjectsByType<NonPC>(FindObjectsSortMode.None));
        }

        #endregion

        #region Builder layout

        void DrawBuilderTab()
        {
            EditorGUILayout.BeginHorizontal();

            DrawItemPalette();

            EditorGUILayout.BeginVertical();
            DrawMapToolbar();

            float mapHeight = Mathf.Max(280f, position.height - 200f);
            float mapWidth = Mathf.Max(300f, position.width - PaletteWidth - 28f);
            Rect r = GUILayoutUtility.GetRect(mapWidth, mapHeight);
            mapRect = new Rect(r.x + 8f, r.y, r.width - 8f, r.height);

            DrawMapBackground();
            HandleMapInput();
            DrawMapContent();
            DrawPlacementGhost();

            detailScroll = EditorGUILayout.BeginScrollView(detailScroll, GUILayout.Height(200));
            DrawSelectionDetails();
            EditorGUILayout.EndScrollView();

            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
        }

        void DrawItemPalette()
        {
            EditorGUILayout.BeginVertical(GUI.skin.box, GUILayout.Width(PaletteWidth));
            EditorGUILayout.LabelField("ITEMS", EditorStyles.boldLabel);

            EditorGUILayout.Space(4);

            tool = DrawToolButton(tool, PlacementTool.Path, "Path", "Create a traffic path with start/end points.");
            tool = DrawToolButton(tool, PlacementTool.IdlePoint, "Idle Point", "Create a point NPCs walk to and stay.");
            tool = DrawToolButton(tool, PlacementTool.Formation, "Formation", "Create a line/circle formation for NPCs.");
            tool = DrawToolButton(tool, PlacementTool.NPC, "NPC", "Place an NPC prefab instance from the folder.");
            tool = DrawToolButton(tool, PlacementTool.Zone, "Zone", "Create an NPC wander zone (circle or polygon).");
            if (selection.Type == MapSelectionType.Path && selection.Target is TrafficPath)
                tool = DrawToolButton(tool, PlacementTool.PathCurvePoint, "Curve Pt", "Click map to add a curve point to the selected path.");

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Placement", EditorStyles.miniBoldLabel);

            if (tool == PlacementTool.Formation)
            {
                newFormationType = (FormationMarker.FormationType)EditorGUILayout.EnumPopup("Type", newFormationType);
                newFormationSpacing = Mathf.Max(0.5f, EditorGUILayout.FloatField("Spacing", newFormationSpacing));
                if (newFormationType == FormationMarker.FormationType.Circle)
                    newFormationRadius = Mathf.Max(1f, EditorGUILayout.FloatField("Radius", newFormationRadius));
            }
            else if (tool == PlacementTool.NPC)
            {
                npcPrefab = DrawNPCPrefabInventory("NPC Prefab", npcPrefab, columns: 2, height: 200f);
                if (npcPrefab == null)
                    EditorGUILayout.HelpBox("Choose an NPC prefab from the folder inventory before placing.", MessageType.Warning);
            }
            else if (tool == PlacementTool.Path)
            {
                EditorGUILayout.HelpBox("Click to place start point, then click again for end point.", MessageType.Info);
            }

            if (tool != PlacementTool.None && GUILayout.Button("Cancel Tool (Esc)"))
                tool = PlacementTool.None;

            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Click an item, then click the map to place it.", EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.EndVertical();
        }

        PlacementTool DrawToolButton(PlacementTool current, PlacementTool value, string label, string tooltip)
        {
            bool active = GUILayout.Toggle(current == value, new GUIContent(label, tooltip), "Button", GUILayout.Height(28));
            return active ? value : current == value ? PlacementTool.None : current;
        }

        void RefreshNPCPrefabs()
        {
            npcPrefabs.Clear();
            npcPrefabPreviews.Clear();

            if (npcPrefabFolder == null)
                return;

            string folderPath = AssetDatabase.GetAssetPath(npcPrefabFolder);
            if (string.IsNullOrEmpty(folderPath) || !AssetDatabase.IsValidFolder(folderPath))
                return;

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { folderPath }))
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (prefab != null)
                    npcPrefabs.Add(prefab);
            }

            npcPrefabs.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        }

        Texture NPCPrefabPreview(GameObject prefab)
        {
            if (npcPrefabPreviews.TryGetValue(prefab, out Texture cached) && cached != null)
                return cached;

            Texture preview = AssetPreview.GetAssetPreview(prefab);
            if (preview == null)
                preview = AssetPreview.GetMiniThumbnail(prefab);

            if (preview != null)
                npcPrefabPreviews[prefab] = preview;

            return preview;
        }

        GameObject DrawNPCPrefabInventory(string label, GameObject current, int columns, float height)
        {
            EditorGUILayout.LabelField(label, EditorStyles.miniBoldLabel);

            EditorGUI.BeginChangeCheck();
            npcPrefabFolder = (DefaultAsset)EditorGUILayout.ObjectField("Prefab Folder", npcPrefabFolder, typeof(DefaultAsset), false);
            if (EditorGUI.EndChangeCheck())
                RefreshNPCPrefabs();

            string folderPath = npcPrefabFolder != null ? AssetDatabase.GetAssetPath(npcPrefabFolder) : null;
            bool folderValid = !string.IsNullOrEmpty(folderPath) && AssetDatabase.IsValidFolder(folderPath);

            if (npcPrefabFolder != null && !folderValid)
            {
                EditorGUILayout.HelpBox("Select a folder under Assets that contains prefabs.", MessageType.Warning);
                return current;
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Refresh", EditorStyles.miniButton, GUILayout.Width(70)))
                RefreshNPCPrefabs();
            EditorGUILayout.LabelField(npcPrefabs.Count == 1 ? "1 prefab" : $"{npcPrefabs.Count} prefabs", EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();

            if (npcPrefabFolder == null)
            {
                EditorGUILayout.HelpBox("Pick a folder to load prefabs as an inventory.", MessageType.Info);
                return current;
            }

            if (npcPrefabs.Count == 0)
            {
                EditorGUILayout.HelpBox("No prefabs found in that folder.", MessageType.Info);
                return current;
            }

            GameObject selected = current;
            npcPrefabScroll = EditorGUILayout.BeginScrollView(npcPrefabScroll, GUILayout.Height(height));

            int index = 0;
            while (index < npcPrefabs.Count)
            {
                EditorGUILayout.BeginHorizontal();
                for (int c = 0; c < columns && index < npcPrefabs.Count; c++, index++)
                {
                    GameObject prefab = npcPrefabs[index];
                    if (prefab == null)
                        continue;

                    Texture preview = NPCPrefabPreview(prefab);
                    GUIContent content = new GUIContent(preview, prefab.name);
                    bool isSelected = selected == prefab;

                    if (GUILayout.Toggle(isSelected, content, "Button", GUILayout.Width(76), GUILayout.Height(66)))
                    {
                        if (selected != prefab)
                            selected = prefab;
                    }
                }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
            return selected;
        }

        void DrawMapToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            showPaths = GUILayout.Toggle(showPaths, "Paths", EditorStyles.toolbarButton, GUILayout.Width(55));
            showIdlePoints = GUILayout.Toggle(showIdlePoints, "Idle", EditorStyles.toolbarButton, GUILayout.Width(45));
            showFormations = GUILayout.Toggle(showFormations, "Form", EditorStyles.toolbarButton, GUILayout.Width(45));
            showNPCs = GUILayout.Toggle(showNPCs, "NPCs", EditorStyles.toolbarButton, GUILayout.Width(50));
            showZones = GUILayout.Toggle(showZones, "Zones", EditorStyles.toolbarButton, GUILayout.Width(50));

            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Frame All", EditorStyles.toolbarButton, GUILayout.Width(70)))
                mapFrameAll = true;
            if (GUILayout.Button("+", EditorStyles.toolbarButton, GUILayout.Width(24))) mapSize *= 0.8f;
            if (GUILayout.Button("-", EditorStyles.toolbarButton, GUILayout.Width(24))) mapSize *= 1.25f;
            EditorGUILayout.EndHorizontal();

            string hint = tool switch
            {
                PlacementTool.Path => "Click map: place path start, then end",
                PlacementTool.IdlePoint => "Click map: place idle point",
                PlacementTool.Formation => "Click map: place formation",
                PlacementTool.NPC => "Click map: place NPC",
                PlacementTool.PathCurvePoint => "Click map: add curve point to selected path",
                PlacementTool.Zone => "Click map: place NPC zone",
                _ => "Click: select • Drag: move • Right-drag/Alt+drag: pan • Scroll: zoom • Del: delete"
            };
            EditorGUILayout.LabelField(hint, EditorStyles.miniLabel);
        }

        #endregion

        #region Map coordinates / input

        Vector2 WorldToMap(Vector3 world)
        {
            float scale = MapPixelsPerUnit;
            Vector2 half = new Vector2(mapRect.width, mapRect.height) * 0.5f;
            return new Vector2(
                mapRect.x + half.x + (world.x - mapCenter.x) * scale,
                mapRect.y + half.y - (world.z - mapCenter.z) * scale);
        }

        Vector3 MapToWorld(Vector2 mapPos)
        {
            float scale = MapPixelsPerUnit;
            Vector2 half = new Vector2(mapRect.width, mapRect.height) * 0.5f;
            return new Vector3(
                mapCenter.x + (mapPos.x - (mapRect.x + half.x)) / scale,
                0f,
                mapCenter.z - (mapPos.y - (mapRect.y + half.y)) / scale);
        }

        float MapPixelsPerUnit => Mathf.Min(mapRect.width, mapRect.height) / Mathf.Max(0.01f, mapSize);

        Vector3 SnapToGround(Vector3 position)
        {
            Vector3 origin = new Vector3(position.x, 500f, position.z);
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 1000f, -1, QueryTriggerInteraction.Ignore))
                return hit.point;

            if (NavMesh.SamplePosition(position, out NavMeshHit navHit, 20f, NavMesh.AllAreas))
                return navHit.position;

            return new Vector3(position.x, 0f, position.z);
        }

        void DrawMapBackground()
        {
            EditorGUI.DrawRect(mapRect, new Color(0.13f, 0.14f, 0.16f, 1f));
            Handles.BeginGUI();
            Handles.color = new Color(1f, 1f, 1f, 0.08f);

            float step = 5f;
            Vector3 min = MapToWorld(new Vector2(mapRect.x, mapRect.y + mapRect.height));
            Vector3 max = MapToWorld(new Vector2(mapRect.x + mapRect.width, mapRect.y));
            for (float x = Mathf.Floor(min.x / step) * step; x <= max.x; x += step)
            {
                Handles.DrawLine(WorldToMap(new Vector3(x, 0, min.z)), WorldToMap(new Vector3(x, 0, max.z)));
            }
            for (float z = Mathf.Floor(min.z / step) * step; z <= max.z; z += step)
            {
                Handles.DrawLine(WorldToMap(new Vector3(min.x, 0, z)), WorldToMap(new Vector3(max.x, 0, z)));
            }
            Handles.EndGUI();
        }

        void FrameAll()
        {
            RefreshSceneObjects();
            Bounds? bounds = null;

            void Include(Vector3 p)
            {
                if (!bounds.HasValue) bounds = new Bounds(p, Vector3.zero);
                else bounds.Value.Encapsulate(p);
            }

            foreach (TrafficPath path in paths)
            {
                if (path == null) continue;
                if (path.StartPoint != null) Include(path.StartPoint.position);
                if (path.EndPoint != null) Include(path.EndPoint.position);
                foreach (Transform point in path.CurvePoints)
                    if (point != null) Include(point.position);
            }
            foreach (IdlePointMarker point in idlePoints) if (point != null) Include(point.Position);
            foreach (FormationMarker formation in formations) if (formation != null) Include(formation.transform.position);
            foreach (NPCZone zone in zones)
            {
                if (zone == null) continue;
                Include(zone.transform.position + new Vector3(zone.Radius, 0f, 0f));
                Include(zone.transform.position + new Vector3(-zone.Radius, 0f, -zone.Radius));
                Include(zone.transform.position + new Vector3(zone.Radius, 0f, -zone.Radius));
                Include(zone.transform.position + new Vector3(-zone.Radius, 0f, zone.Radius));
            }
            if (showNPCs)
                foreach (NonPC npc in npcs) if (npc != null) Include(npc.Position);

            if (!bounds.HasValue) { mapCenter = Vector3.zero; mapSize = 30f; return; }

            Bounds b = bounds.Value;
            mapCenter = new Vector3(b.center.x, 0f, b.center.z);
            mapSize = Mathf.Max(10f, Mathf.Max(b.size.x, b.size.z) * 1.2f);
        }

        void HandleMapInput()
        {
            Event e = Event.current;
            if (!mapRect.Contains(e.mousePosition))
                return;

            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape && tool != PlacementTool.None)
            {
                tool = PlacementTool.None;
                e.Use();
                return;
            }

            switch (e.type)
            {
                case EventType.ScrollWheel:
                    mapSize *= e.delta.y > 0 ? 1.15f : 0.87f;
                    mapSize = Mathf.Clamp(mapSize, 2f, 500f);
                    e.Use();
                    break;

                case EventType.MouseDown:
                    mapLastMouse = e.mousePosition;
                    if (e.button == 2 || (e.button == 0 && e.alt))
                    {
                        mapPanning = true;
                        e.Use();
                    }
                    else if (e.button == 0)
                    {
                        Vector3 world = MapToWorld(e.mousePosition);
                        if (tool != PlacementTool.None)
                        {
                            PlaceItem(world);
                            e.Use();
                        }
                        else
                        {
                            MapSelection hit = HitTest(e.mousePosition);
                            if (hit.Type != MapSelectionType.None)
                            {
                                selection = hit;
                                Selection.activeObject = hit.Target;
                                BeginDrag(hit, world);
                                e.Use();
                            }
                        }
                    }
                    break;

                case EventType.MouseDrag:
                    Vector2 delta = e.mousePosition - mapLastMouse;
                    mapLastMouse = e.mousePosition;

                    if (mapPanning || e.button == 2 || (e.button == 0 && e.alt))
                    {
                        mapCenter.x -= delta.x / MapPixelsPerUnit;
                        mapCenter.z += delta.y / MapPixelsPerUnit;
                        e.Use();
                    }
                    else if (dragTransform != null)
                    {
                        Vector3 world = MapToWorld(e.mousePosition);
                        if (!dragUndoRecorded)
                        {
                            Undo.RecordObject(dragTransform, "Move Map Item");
                            dragUndoRecorded = true;
                        }

                        Vector3 position = dragTransform.position;
                        position.x = world.x + dragGrabOffset.x;
                        position.z = world.z + dragGrabOffset.z;
                        dragTransform.position = position;
                        e.Use();
                    }
                    break;

                case EventType.MouseUp:
                    mapPanning = false;
                    dragTransform = null;
                    dragUndoRecorded = false;
                    break;

                case EventType.KeyDown:
                    if (e.keyCode == KeyCode.Delete || e.keyCode == KeyCode.Backspace)
                        DeleteSelection();
                    break;
            }

            if (mapFrameAll)
            {
                mapFrameAll = false;
                FrameAll();
            }
        }

        void BeginDrag(MapSelection hit, Vector3 world)
        {
            dragTransform = null;
            dragUndoRecorded = false;

            switch (hit.Type)
            {
                case MapSelectionType.Path:
                    if (hit.Target is TrafficPath tp)
                    {
                        // drag the path object itself; start/end points are children
                        dragTransform = tp.transform;
                    }
                    break;
                case MapSelectionType.CurvePoint:
                    if (hit.Target is Transform point)
                        dragTransform = point;
                    break;
                case MapSelectionType.IdlePoint:
                case MapSelectionType.Formation:
                case MapSelectionType.Zone:
                    if (hit.Target is Component comp)
                        dragTransform = comp.transform;
                    break;
                case MapSelectionType.NPC:
                    if (!Application.isPlaying && hit.Target is NonPC npc)
                        dragTransform = npc.transform;
                    break;
            }

            if (dragTransform != null)
                dragGrabOffset = dragTransform.position - world;
        }

        MapSelection HitTest(Vector2 mousePos)
        {
            const float markerRadius = 12f;
            const float npcRadius = 10f;

            // NPCs first (smallest)
            if (showNPCs)
            {
                foreach (NonPC npc in npcs)
                {
                    if (npc == null) continue;
                    if (Vector2.Distance(WorldToMap(npc.Position), mousePos) <= npcRadius)
                        return new MapSelection { Type = MapSelectionType.NPC, Target = npc };
                }
            }

            // Idle points
            if (showIdlePoints)
            {
                for (int i = idlePoints.Count - 1; i >= 0; i--)
                {
                    IdlePointMarker point = idlePoints[i];
                    if (point == null) continue;
                    if (Vector2.Distance(WorldToMap(point.Position), mousePos) <= markerRadius)
                        return new MapSelection { Type = MapSelectionType.IdlePoint, Target = point };
                }
            }

            // Formations
            if (showFormations)
            {
                for (int i = formations.Count - 1; i >= 0; i--)
                {
                    FormationMarker formation = formations[i];
                    if (formation == null) continue;
                    if (Vector2.Distance(WorldToMap(formation.transform.position), mousePos) <= markerRadius)
                        return new MapSelection { Type = MapSelectionType.Formation, Target = formation };
                }
            }

            // Paths (check start/end points)
            if (showPaths)
            {
                foreach (TrafficPath path in paths)
                {
                    if (path == null) continue;
                    if (path.CurvePoints != null)
                    {
                        foreach (Transform point in path.CurvePoints)
                        {
                            if (point == null) continue;
                            if (Vector2.Distance(WorldToMap(point.position), mousePos) <= markerRadius)
                                return new MapSelection { Type = MapSelectionType.CurvePoint, Target = point };
                        }
                    }
                    if (path.StartPoint != null &&
                        Vector2.Distance(WorldToMap(path.StartPoint.position), mousePos) <= markerRadius)
                        return new MapSelection { Type = MapSelectionType.Path, Target = path };
                    if (path.EndPoint != null &&
                        Vector2.Distance(WorldToMap(path.EndPoint.position), mousePos) <= markerRadius)
                        return new MapSelection { Type = MapSelectionType.Path, Target = path };
                }
            }

            // Zones last — they're large areas, everything else wins
            if (showZones)
            {
                Vector3 world = MapToWorld(mousePos);
                for (int i = zones.Count - 1; i >= 0; i--)
                {
                    NPCZone zone = zones[i];
                    if (zone != null && zone.Contains(world))
                        return new MapSelection { Type = MapSelectionType.Zone, Target = zone };
                }
            }

            return new MapSelection { Type = MapSelectionType.None };
        }

        #endregion

        #region Placement / deletion

        Vector3 pendingPathStart;
        bool hasPendingPathStart;

        void PlaceItem(Vector3 world)
        {
            Vector3 position = SnapToGround(world);

            switch (tool)
            {
                case PlacementTool.Path:
                    PlacePathPoint(position);
                    break;
                case PlacementTool.IdlePoint:
                    CreateIdlePoint(position);
                    break;
                case PlacementTool.Formation:
                    CreateFormation(position);
                    break;
                case PlacementTool.NPC:
                    CreateNPCInstance(position);
                    break;
                case PlacementTool.PathCurvePoint:
                    PlaceCurvePoint(position);
                    break;
                case PlacementTool.Zone:
                    CreateZone(position);
                    break;
            }
        }

        Transform GetOrCreateMapRoot()
        {
            GameObject root = GameObject.Find("NPC Traffic Map");
            if (root == null)
            {
                root = new GameObject("NPC Traffic Map");
                Undo.RegisterCreatedObjectUndo(root, "Create NPC Traffic Map");
            }
            return root.transform;
        }

        GameObject CreateMapObject(string name, Vector3 position)
        {
            GameObject go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, $"Place {name}");
            go.transform.position = position;
            go.transform.SetParent(GetOrCreateMapRoot(), true);
            return go;
        }

        void PlacePathPoint(Vector3 position)
        {
            if (!hasPendingPathStart)
            {
                // first click: create path with start point
                GameObject go = CreateMapObject("Traffic Path", position);
                TrafficPath path = go.AddComponent<TrafficPath>();

                GameObject startGO = new GameObject("Start");
                Undo.RegisterCreatedObjectUndo(startGO, "Place Path Start");
                startGO.transform.SetParent(go.transform, false);
                startGO.transform.localPosition = Vector3.zero;
                startGO.transform.position = position;

                GameObject endGO = new GameObject("End");
                Undo.RegisterCreatedObjectUndo(endGO, "Place Path End");
                endGO.transform.SetParent(go.transform, false);
                endGO.transform.localPosition = new Vector3(5f, 0f, 0f);
                endGO.transform.position = SnapToGround(position + new Vector3(5f, 0f, 0f));

                path.StartPoint = startGO.transform;
                path.EndPoint = endGO.transform;

                selection = new MapSelection { Type = MapSelectionType.Path, Target = path };
                Selection.activeGameObject = go;
                hasPendingPathStart = false; // single click creates full path
                mapFrameAll = paths.Count == 0;
            }
        }

        void CreateIdlePoint(Vector3 position)
        {
            GameObject go = CreateMapObject($"Idle Point {idlePoints.Count + 1}", position);
            IdlePointMarker point = go.AddComponent<IdlePointMarker>();
            selection = new MapSelection { Type = MapSelectionType.IdlePoint, Target = point };
            Selection.activeGameObject = go;
        }

        void CreateFormation(Vector3 position)
        {
            GameObject go = CreateMapObject($"Formation {formations.Count + 1}", position);
            FormationMarker formation = go.AddComponent<FormationMarker>();
            formation.Type = newFormationType;
            formation.Spacing = newFormationSpacing;
            formation.Radius = newFormationRadius;

            selection = new MapSelection { Type = MapSelectionType.Formation, Target = formation };
            Selection.activeGameObject = go;
        }

        void PlaceCurvePoint(Vector3 position)
        {
            if (selection.Type == MapSelectionType.Path && selection.Target is TrafficPath path)
            {
                AddCurvePoint(path, position);
                selection = new MapSelection { Type = MapSelectionType.Path, Target = path };
            }
        }

        void CreateZone(Vector3 position)
        {
            GameObject go = CreateMapObject($"NPC Zone {zones.Count + 1}", position);
            NPCZone zone = go.AddComponent<NPCZone>();
            zone.Radius = 8f;

            selection = new MapSelection { Type = MapSelectionType.Zone, Target = zone };
            Selection.activeGameObject = go;
        }

        void CreateNPCInstance(Vector3 position)
        {
            if (npcPrefab == null)
            {
                Debug.LogWarning("NPC Traffic Builder: choose a prefab before placing.");
                return;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(npcPrefab);
            Undo.RegisterCreatedObjectUndo(instance, "Place NPC");
            instance.transform.SetParent(GetOrCreateMapRoot(), true);
            instance.transform.position = position;

            NonPC npcComponent = instance.GetComponent<NonPC>();
            selection = new MapSelection { Type = MapSelectionType.NPC, Target = npcComponent };
            Selection.activeGameObject = instance;
        }

        void DeleteSelection()
        {
            switch (selection.Type)
            {
                case MapSelectionType.CurvePoint:
                    if (selection.Target is Transform point)
                    {
                        TrafficPath owner = point.GetComponentInParent<TrafficPath>();
                        if (owner != null)
                        {
                            Undo.RecordObject(owner, "Remove Curve Point");
                            owner.CurvePoints.Remove(point);
                            EditorUtility.SetDirty(owner);
                        }
                        Undo.DestroyObjectImmediate(point.gameObject);
                        selection.Type = MapSelectionType.None;
                    }
                    break;
                case MapSelectionType.Path:
                case MapSelectionType.IdlePoint:
                case MapSelectionType.Formation:
                case MapSelectionType.Zone:
                    if (selection.Target is Component component)
                    {
                        Undo.DestroyObjectImmediate(component.gameObject);
                        selection.Type = MapSelectionType.None;
                    }
                    break;
                case MapSelectionType.NPC:
                    if (!Application.isPlaying && selection.Target is NonPC npc)
                    {
                        Undo.DestroyObjectImmediate(npc.gameObject);
                        selection.Type = MapSelectionType.None;
                    }
                    break;
            }
        }

        #endregion

        #region Map drawing

        static readonly Color PathColor = new Color(0.2f, 0.8f, 1f, 0.9f);
        static readonly Color IdleColor = new Color(0.4f, 1f, 0.6f, 0.9f);
        static readonly Color FormationColor = new Color(1f, 0.6f, 0.2f, 0.9f);
        static readonly Color NpcColor = new Color(1f, 0.85f, 0.3f, 0.9f);

        void DrawMapContent()
        {
            Handles.BeginGUI();

            if (showPaths)
                foreach (TrafficPath path in paths)
                    if (path != null) DrawPathOnMap(path);

            if (showIdlePoints)
                foreach (IdlePointMarker point in idlePoints)
                    if (point != null) DrawIdlePointOnMap(point);

            if (showFormations)
                foreach (FormationMarker formation in formations)
                    if (formation != null) DrawFormationOnMap(formation);

            if (showNPCs)
                foreach (NonPC npc in npcs)
                    if (npc != null) DrawNPCOnMap(npc);

            if (showZones)
                foreach (NPCZone zone in zones)
                    if (zone != null) DrawZoneOnMap(zone);

            Handles.EndGUI();
        }

        void DrawPathOnMap(TrafficPath path)
        {
            List<Vector2> pts = new List<Vector2>();
            if (path.StartPoint != null) pts.Add(WorldToMap(path.StartPoint.position));
            if (path.CurvePoints != null)
                foreach (Transform point in path.CurvePoints)
                    if (point != null) pts.Add(WorldToMap(point.position));
            if (path.EndPoint != null) pts.Add(WorldToMap(path.EndPoint.position));
            if (pts.Count < 2) return;

            bool sel = selection.Type == MapSelectionType.Path && selection.Target == path;
            bool pointSel = selection.Type == MapSelectionType.CurvePoint &&
                            selection.Target is Transform t && t.GetComponentInParent<TrafficPath>() == path;

            Handles.color = (sel || pointSel) ? Color.white : PathColor;
            for (int i = 0; i < pts.Count - 1; i++)
                Handles.DrawLine(new Vector3(pts[i].x, pts[i].y, 0f), new Vector3(pts[i + 1].x, pts[i + 1].y, 0f), 3f);

            // direction arrow on every segment so curves read correctly
            int midSeg = (pts.Count - 1) / 2;
            Vector2 labelPos = (pts[midSeg] + pts[midSeg + 1]) * 0.5f;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector2 mid = (pts[i] + pts[i + 1]) * 0.5f;
                Vector2 dir = pts[i + 1] - pts[i];
                if (dir.sqrMagnitude < 0.01f) continue;
                dir.Normalize();
                Vector2 perp = new Vector2(-dir.y, dir.x) * 6f;
                Handles.DrawLine(new Vector3(mid.x, mid.y, 0f), new Vector3(mid.x + dir.x * 10f - perp.x, mid.y + dir.y * 10f - perp.y, 0f), 2f);
                Handles.DrawLine(new Vector3(mid.x, mid.y, 0f), new Vector3(mid.x + dir.x * 10f + perp.x, mid.y + dir.y * 10f + perp.y, 0f), 2f);
            }

            Handles.DrawSolidDisc(new Vector3(pts[0].x, pts[0].y, 0f), Vector3.forward, sel ? 10f : 8f);
            Handles.DrawSolidDisc(new Vector3(pts[pts.Count - 1].x, pts[pts.Count - 1].y, 0f), Vector3.forward, sel ? 10f : 8f);
            for (int i = 1; i < pts.Count - 1; i++)
                Handles.DrawSolidDisc(new Vector3(pts[i].x, pts[i].y, 0f), Vector3.forward, pointSel ? 9f : 6f);

            Handles.Label(pts[0] + new Vector2(10, -10), "A", EditorStyles.miniBoldLabel);
            Handles.Label(pts[pts.Count - 1] + new Vector2(10, -10), "B", EditorStyles.miniBoldLabel);
            for (int i = 1; i < pts.Count - 1; i++)
                Handles.Label(pts[i] + new Vector2(10, -10), $"CP{i}", EditorStyles.miniLabel);
            Handles.Label(labelPos + new Vector2(0, -12), path.name, EditorStyles.miniLabel);
        }

        void DrawIdlePointOnMap(IdlePointMarker point)
        {
            Vector2 sp = WorldToMap(point.Position);
            bool sel = selection.Type == MapSelectionType.IdlePoint && selection.Target == point;
            Handles.color = sel ? Color.white : IdleColor;
            Handles.DrawSolidDisc(new Vector3(sp.x, sp.y, 0f), Vector3.forward, sel ? 9f : 7f);
            Handles.Label(sp + new Vector2(10, -10), point.gameObject.name, EditorStyles.miniLabel);
        }

        void DrawFormationOnMap(FormationMarker formation)
        {
            Vector2 center = WorldToMap(formation.transform.position);
            bool sel = selection.Type == MapSelectionType.Formation && selection.Target == formation;
            Handles.color = sel ? Color.white : FormationColor;

            int count = formation.Members.Count;
            if (count > 0)
            {
                for (int i = 0; i < count; i++)
                {
                    Vector2 slot = WorldToMap(formation.GetSlotPosition(i));
                    Handles.DrawWireDisc(new Vector3(slot.x, slot.y, 0f), Vector3.forward, 6f);
                }
            }
            else
            {
                Handles.DrawWireDisc(new Vector3(center.x, center.y, 0f), Vector3.forward, formation.Radius * MapPixelsPerUnit);
            }

            Handles.Label(center + new Vector2(0, -14), formation.gameObject.name, EditorStyles.miniLabel);
        }

        void DrawNPCOnMap(NonPC npc)
        {
            Vector2 sp = WorldToMap(npc.Position);
            bool sel = selection.Type == MapSelectionType.NPC && selection.Target == npc;
            Handles.color = sel ? Color.white : NpcColor;
            Handles.DrawSolidDisc(new Vector3(sp.x, sp.y, 0f), Vector3.forward, sel ? 8f : 6f);
            Handles.Label(sp + new Vector2(9, -9), npc.name, EditorStyles.miniLabel);
        }

        static readonly Color ZoneColor = new Color(0.4f, 0.7f, 1f, 0.35f);

        void DrawZoneOnMap(NPCZone zone)
        {
            bool sel = selection.Type == MapSelectionType.Zone && selection.Target == zone;
            Handles.color = sel ? new Color(1f, 1f, 1f, 0.8f) : ZoneColor;

            if (zone.IsPolygon)
            {
                int n = zone.Polygon.Count;
                for (int i = 0; i < n; i++)
                {
                    Vector2 a = WorldToMap(zone.transform.TransformPoint(zone.Polygon[i]));
                    Vector2 b = WorldToMap(zone.transform.TransformPoint(zone.Polygon[(i + 1) % n]));
                    Handles.DrawLine(new Vector3(a.x, a.y, 0f), new Vector3(b.x, b.y, 0f), 2f);
                }
            }
            else
            {
                Vector2 center = WorldToMap(zone.transform.position);
                Handles.DrawWireDisc(new Vector3(center.x, center.y, 0f), Vector3.forward, zone.Radius * MapPixelsPerUnit);
            }

            Vector2 labelPos = WorldToMap(zone.transform.position);
            Handles.Label(labelPos + new Vector2(10, -10), zone.gameObject.name, EditorStyles.miniLabel);
        }

        void DrawPlacementGhost()
        {
            if (tool == PlacementTool.None || !mapRect.Contains(Event.current.mousePosition))
                return;

            Vector3 world = SnapToGround(MapToWorld(Event.current.mousePosition));
            Vector2 p = WorldToMap(world);
            Handles.BeginGUI();

            switch (tool)
            {
                case PlacementTool.Path:
                case PlacementTool.PathCurvePoint:
                    Handles.color = new Color(PathColor.r, PathColor.g, PathColor.b, 0.6f);
                    Handles.DrawWireDisc(new Vector3(p.x, p.y, 0f), Vector3.forward, 10f);
                    break;
                case PlacementTool.IdlePoint:
                    Handles.color = new Color(IdleColor.r, IdleColor.g, IdleColor.b, 0.7f);
                    Handles.DrawSolidDisc(new Vector3(p.x, p.y, 0f), Vector3.forward, 7f);
                    break;
                case PlacementTool.Formation:
                    Handles.color = new Color(FormationColor.r, FormationColor.g, FormationColor.b, 0.7f);
                    Handles.DrawWireDisc(new Vector3(p.x, p.y, 0f), Vector3.forward, newFormationRadius * MapPixelsPerUnit);
                    break;
                case PlacementTool.NPC:
                    Handles.color = new Color(NpcColor.r, NpcColor.g, NpcColor.b, 0.8f);
                    Handles.DrawSolidDisc(new Vector3(p.x, p.y, 0f), Vector3.forward, 7f);
                    break;
                case PlacementTool.Zone:
                    Handles.color = new Color(ZoneColor.r, ZoneColor.g, ZoneColor.b, 0.8f);
                    Handles.DrawWireDisc(new Vector3(p.x, p.y, 0f), Vector3.forward, 8f * MapPixelsPerUnit);
                    break;
            }

            Handles.Label(p + new Vector2(10, -10), world.ToString("F1"), EditorStyles.miniLabel);
            Handles.EndGUI();
        }

        #endregion

        #region Selection details

        void DrawSelectionDetails()
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Selection", EditorStyles.boldLabel);

            if (selection.Type == MapSelectionType.None)
            {
                EditorGUILayout.LabelField("Nothing selected. Pick an item and click the map.", EditorStyles.miniLabel);
                return;
            }

            EditorGUILayout.BeginVertical(GUI.skin.box);
            switch (selection.Type)
            {
                case MapSelectionType.Path:
                    DrawPathDetails((TrafficPath)selection.Target);
                    break;
                case MapSelectionType.IdlePoint:
                    DrawIdlePointDetails((IdlePointMarker)selection.Target);
                    break;
                case MapSelectionType.Formation:
                    DrawFormationDetails((FormationMarker)selection.Target);
                    break;
                case MapSelectionType.NPC:
                    DrawNPCDetails((NonPC)selection.Target);
                    break;
                case MapSelectionType.CurvePoint:
                    DrawCurvePointDetails((Transform)selection.Target);
                    break;
                case MapSelectionType.Zone:
                    DrawZoneDetails((NPCZone)selection.Target);
                    break;
            }
            EditorGUILayout.EndVertical();
        }

        void DrawPathDetails(TrafficPath path)
        {
            if (path == null) { selection.Type = MapSelectionType.None; return; }

            EditorGUILayout.ObjectField("Path", path, typeof(TrafficPath), true);

            EditorGUI.BeginChangeCheck();
            Transform start = (Transform)EditorGUILayout.ObjectField("Start Point", path.StartPoint, typeof(Transform), true);
            Transform end = (Transform)EditorGUILayout.ObjectField("End Point", path.EndPoint, typeof(Transform), true);
            float spawnInterval = EditorGUILayout.FloatField("Spawn Interval", path.SpawnInterval);
            float spawnIntervalRandom = EditorGUILayout.FloatField("Interval Random", path.SpawnIntervalRandom);
            int maxNPCs = EditorGUILayout.IntField("Max NPCs", path.MaxNPCs);
            bool despawnAtEnd = EditorGUILayout.Toggle("Despawn at End", path.DespawnAtEnd);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(path, "Edit Traffic Path");
                path.StartPoint = start;
                path.EndPoint = end;
                path.SpawnInterval = Mathf.Max(0.5f, spawnInterval);
                path.SpawnIntervalRandom = Mathf.Max(0f, spawnIntervalRandom);
                path.MaxNPCs = Mathf.Max(1, maxNPCs);
                path.DespawnAtEnd = despawnAtEnd;
                EditorUtility.SetDirty(path);
            }

            EditorGUILayout.LabelField($"Active NPCs: {path.ActiveNPCCount}", EditorStyles.miniLabel);

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Curve Points", EditorStyles.miniBoldLabel);
            DrawCurvePointList(path);

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("NPC Prefabs", EditorStyles.miniBoldLabel);
            DrawPrefabList(path.Prefabs);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Select in Hierarchy")) Selection.activeGameObject = path.gameObject;
            if (GUILayout.Button("Delete Path")) { Undo.DestroyObjectImmediate(path.gameObject); selection.Type = MapSelectionType.None; }
            EditorGUILayout.EndHorizontal();
        }

        void DrawCurvePointList(TrafficPath path)
        {
            if (path.CurvePoints == null)
                path.CurvePoints = new List<Transform>();

            for (int i = path.CurvePoints.Count - 1; i >= 0; i--)
            {
                Transform point = path.CurvePoints[i];
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.ObjectField(point, typeof(Transform), true);
                if (GUILayout.Button("Remove", GUILayout.Width(60)))
                {
                    Undo.RecordObject(path, "Remove Curve Point");
                    path.CurvePoints.RemoveAt(i);
                    EditorUtility.SetDirty(path);
                    if (point != null)
                        Undo.DestroyObjectImmediate(point.gameObject);
                }
                EditorGUILayout.EndHorizontal();
            }

            if (path.CurvePoints.Count == 0)
                EditorGUILayout.LabelField("No curve points — path is a straight line.", EditorStyles.miniLabel);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Add Curve Point"))
                AddCurvePoint(path);
            if (GUILayout.Button("Add at Map Click"))
                tool = PlacementTool.PathCurvePoint;
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("Curve points can also be dragged on the map.", EditorStyles.miniLabel);
        }

        void AddCurvePoint(TrafficPath path, Vector3? position = null)
        {
            Undo.RecordObject(path, "Add Curve Point");

            GameObject go = new GameObject($"Curve Point {path.CurvePoints.Count + 1}");
            Undo.RegisterCreatedObjectUndo(go, "Add Curve Point");
            go.transform.SetParent(path.transform, true);

            Vector3 pos;
            if (position.HasValue)
            {
                pos = SnapToGround(position.Value);
            }
            else if (path.EndPoint != null)
            {
                pos = SnapToGround(path.EndPoint.position + new Vector3(2f, 0f, 2f));
            }
            else
            {
                pos = SnapToGround(path.transform.position + new Vector3(3f, 0f, 0f));
            }
            go.transform.position = pos;

            path.CurvePoints.Add(go.transform);
            EditorUtility.SetDirty(path);

            selection = new MapSelection { Type = MapSelectionType.CurvePoint, Target = go.transform };
        }

        void DrawCurvePointDetails(Transform point)
        {
            if (point == null) { selection.Type = MapSelectionType.None; return; }

            EditorGUILayout.ObjectField("Curve Point", point, typeof(Transform), true);

            TrafficPath owner = point.GetComponentInParent<TrafficPath>();
            if (owner != null && GUILayout.Button("Select Path"))
            {
                selection = new MapSelection { Type = MapSelectionType.Path, Target = owner };
                Selection.activeObject = owner;
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Select in Hierarchy")) Selection.activeGameObject = point.gameObject;
            if (GUILayout.Button("Delete Point"))
            {
                if (owner != null)
                {
                    Undo.RecordObject(owner, "Remove Curve Point");
                    owner.CurvePoints.Remove(point);
                    EditorUtility.SetDirty(owner);
                }
                Undo.DestroyObjectImmediate(point.gameObject);
                selection.Type = MapSelectionType.None;
            }
            EditorGUILayout.EndHorizontal();
        }

        void DrawZoneDetails(NPCZone zone)
        {
            if (zone == null) { selection.Type = MapSelectionType.None; return; }

            EditorGUILayout.ObjectField("Zone", zone, typeof(NPCZone), true);

            EditorGUI.BeginChangeCheck();
            float radius = EditorGUILayout.FloatField("Radius", zone.Radius);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(zone, "Edit NPC Zone");
                zone.Radius = Mathf.Max(1f, radius);
                EditorUtility.SetDirty(zone);
            }

            EditorGUILayout.LabelField(zone.IsPolygon
                ? $"Polygon mode — {zone.PointCount} points (edit in Scene view)"
                : "Circle mode", EditorStyles.miniLabel);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Select in Hierarchy")) Selection.activeGameObject = zone.gameObject;
            if (GUILayout.Button("Delete Zone")) { Undo.DestroyObjectImmediate(zone.gameObject); selection.Type = MapSelectionType.None; }
            EditorGUILayout.EndHorizontal();
        }

        void DrawIdlePointDetails(IdlePointMarker point)
        {
            if (point == null) { selection.Type = MapSelectionType.None; return; }

            EditorGUILayout.ObjectField("Idle Point", point, typeof(IdlePointMarker), true);
            EditorGUILayout.LabelField($"NPCs: {point.AssignedNPCs.Count + point.NPCs.Count}/{point.MaxNPCS}", EditorStyles.miniLabel);

            EditorGUI.BeginChangeCheck();
            bool spawnOnStart = EditorGUILayout.Toggle("Spawn On Start", point.SpawnOnStart);
            float spawnInterval = EditorGUILayout.FloatField("Spawn Interval", point.SpawnInterval);
            float spawnIntervalRandom = EditorGUILayout.FloatField("Interval Random", point.SpawnIntervalRandom);
            int maxNPCs = EditorGUILayout.IntField("Max NPCs", point.MaxNPCS);
            float spawnRadius = EditorGUILayout.FloatField("Spawn Radius", point.SpawnRadius);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(point, "Edit Idle Point");
                point.SpawnOnStart = spawnOnStart;
                point.SpawnInterval = Mathf.Max(0.5f, spawnInterval);
                point.SpawnIntervalRandom = Mathf.Max(0f, spawnIntervalRandom);
                point.MaxNPCS = Mathf.Max(1, maxNPCs);
                point.SpawnRadius = Mathf.Max(0f, spawnRadius);
                EditorUtility.SetDirty(point);
            }

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Spawn Prefabs", EditorStyles.miniBoldLabel);
            DrawPrefabList(point.Prefabs);

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Assigned NPCs", EditorStyles.miniBoldLabel);
            DrawNPCList(point.AssignedNPCs);

            // add NPC from scene
            NonPC addNPC = (NonPC)EditorGUILayout.ObjectField("Add Scene NPC", null, typeof(NonPC), true);
            if (addNPC != null && !point.AssignedNPCs.Contains(addNPC))
            {
                point.AssignedNPCs.Add(addNPC);
                IdlePointMarkerAssign(addNPC, point);
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Select in Hierarchy")) Selection.activeGameObject = point.gameObject;
            if (GUILayout.Button("Delete Point")) { Undo.DestroyObjectImmediate(point.gameObject); selection.Type = MapSelectionType.None; }
            EditorGUILayout.EndHorizontal();
        }

        void IdlePointMarkerAssign(NonPC npc, IdlePointMarker point)
        {
            if (npc == null || point == null) return;

            NPCPathFollower follower = npc.GetComponent<NPCPathFollower>();
            if (follower == null)
                follower = npc.gameObject.AddComponent<NPCPathFollower>();

            follower.SetIdlePoint(point);

            if (!point.AssignedNPCs.Contains(npc))
                point.AssignedNPCs.Add(npc);
        }

        void DrawFormationDetails(FormationMarker formation)
        {
            if (formation == null) { selection.Type = MapSelectionType.None; return; }

            EditorGUILayout.ObjectField("Formation", formation, typeof(FormationMarker), true);

            EditorGUI.BeginChangeCheck();
            FormationMarker.FormationType type = (FormationMarker.FormationType)EditorGUILayout.EnumPopup("Type", formation.Type);
            float spacing = EditorGUILayout.FloatField("Spacing", formation.Spacing);
            float radius = EditorGUILayout.FloatField("Radius", formation.Radius);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(formation, "Edit Formation");
                formation.Type = type;
                formation.Spacing = Mathf.Max(0.5f, spacing);
                formation.Radius = Mathf.Max(1f, radius);
                EditorUtility.SetDirty(formation);
                formation.RefreshPositions();
            }

            EditorGUILayout.LabelField($"Members: {formation.Members.Count}", EditorStyles.miniLabel);

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Members", EditorStyles.miniBoldLabel);
            DrawNPCList(formation.Members);

            // add NPC from scene
            NonPC addNPC = (NonPC)EditorGUILayout.ObjectField("Add Scene NPC", null, typeof(NonPC), true);
            if (addNPC != null && !formation.Members.Contains(addNPC))
            {
                formation.Members.Add(addNPC);
                FormationAssign(addNPC, formation);
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Select in Hierarchy")) Selection.activeGameObject = formation.gameObject;
            if (GUILayout.Button("Delete Formation")) { Undo.DestroyObjectImmediate(formation.gameObject); selection.Type = MapSelectionType.None; }
            EditorGUILayout.EndHorizontal();
        }

        void FormationAssign(NonPC npc, FormationMarker formation)
        {
            if (npc == null || formation == null) return;

            if (!formation.Members.Contains(npc))
                formation.Members.Add(npc);

            formation.RefreshPositions();
        }

        void DrawNPCDetails(NonPC npc)
        {
            if (npc == null) { selection.Type = MapSelectionType.None; return; }

            EditorGUILayout.ObjectField("NPC", npc, typeof(NonPC), true);

            NPCPathFollower follower = npc.GetComponent<NPCPathFollower>();
            string mode = follower != null ? follower.Mode.ToString() : "None";
            EditorGUILayout.LabelField($"Mode: {mode}", EditorStyles.miniLabel);

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("This is a placed scene NPC. Drag it on the map or move it in the Hierarchy.", MessageType.Info);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Select in Hierarchy")) Selection.activeGameObject = npc.gameObject;
                if (GUILayout.Button("Delete NPC")) { Undo.DestroyObjectImmediate(npc.gameObject); selection.Type = MapSelectionType.None; }
                EditorGUILayout.EndHorizontal();
                return;
            }

            // runtime: show assignment options
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Assign to:", EditorStyles.miniBoldLabel);

            EditorGUILayout.BeginHorizontal();
            foreach (TrafficPath path in paths)
            {
                if (path == null) continue;
                if (GUILayout.Button($"Path: {path.name}", GUILayout.Width(100)))
                {
                    follower = follower ?? npc.gameObject.AddComponent<NPCPathFollower>();
                    follower.SetPath(path);
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            foreach (IdlePointMarker point in idlePoints)
            {
                if (point == null) continue;
                if (GUILayout.Button($"Idle: {point.name}", GUILayout.Width(100)))
                {
                    follower = follower ?? npc.gameObject.AddComponent<NPCPathFollower>();
                    follower.SetIdlePoint(point);
                    if (!point.AssignedNPCs.Contains(npc)) point.AssignedNPCs.Add(npc);
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            foreach (FormationMarker formation in formations)
            {
                if (formation == null) continue;
                if (GUILayout.Button($"Form: {formation.name}", GUILayout.Width(100)))
                {
                    follower = follower ?? npc.gameObject.AddComponent<NPCPathFollower>();
                    if (!formation.Members.Contains(npc)) formation.Members.Add(npc);
                    formation.RefreshPositions();
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Release")) follower?.ClearAssignment();
            EditorGUILayout.EndHorizontal();
        }

        #endregion

        #region Helper: prefab/NPC lists

        void DrawPrefabList(List<GameObject> list)
        {
            EditorGUILayout.BeginHorizontal();
            foreach (GameObject prefab in list)
            {
                if (prefab == null) continue;
                EditorGUILayout.ObjectField(prefab, typeof(GameObject), true, GUILayout.Width(120));
            }
            EditorGUILayout.EndHorizontal();

            GameObject newPrefab = (GameObject)EditorGUILayout.ObjectField("Add Prefab", null, typeof(GameObject), false);
            if (newPrefab != null && !list.Contains(newPrefab))
                list.Add(newPrefab);
        }

        void DrawNPCList(List<NonPC> list)
        {
            // show current members
            for (int i = list.Count - 1; i >= 0; i--)
            {
                NonPC npc = list[i];
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.ObjectField(npc, typeof(NonPC), true);
                if (GUILayout.Button("Remove", GUILayout.Width(60)))
                {
                    list.RemoveAt(i);
                    if (npc != null)
                    {
                        NPCPathFollower follower = npc.GetComponent<NPCPathFollower>();
                        follower?.ClearAssignment();
                    }
                }
                EditorGUILayout.EndHorizontal();
            }

            if (list.Count == 0)
                EditorGUILayout.LabelField("No NPCs assigned.", EditorStyles.miniLabel);
        }

        #endregion
    }
}
