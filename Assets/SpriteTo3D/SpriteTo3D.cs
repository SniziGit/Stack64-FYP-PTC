using UnityEngine;
using System.Collections.Generic;

[ExecuteInEditMode]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class SpriteTo3D : MonoBehaviour
{
    public Sprite sprite;
    public Sprite walkSprite;
    public float thickness = 0.1f;
    public Material frontMaterial;
    public Material backMaterial;
    public Material sideMaterial;
    [Space]
    public Material walkFrontMaterial;
    public Material walkBackMaterial;
    public Material walkSideMaterial;

    [Header("Character Profile ScriptObj - overrides fields above when set)")]
    [SerializeField] private CharacterVisualProfile profile;

    private Sprite idleSprite;

    private void Awake()
    {
        idleSprite = sprite;
    }

    /// <summary>
    /// Swaps between idle and walk materials on the MeshRenderer.
    /// Falls back to idle materials if walk materials are not assigned.
    /// Also swaps the sprite and regenerates mesh to match UVs.
    /// </summary>
    public void SetWalkMaterials(bool walking)
    {
        MeshRenderer renderer = GetComponent<MeshRenderer>();
        if (renderer == null) return;

        // ScriptableObject path: profile takes priority when assigned
        if (profile != null)
        {
            CharacterVisualState state = profile.GetState(walking);
            Debug.Log($"[SpriteTo3D] SetWalkMaterials({walking}) profile={profile.name} state={(state != null ? state.name : "null")} valid={(state != null && state.IsValid)}");

            // Fall back to idle if the preferred state is missing fields
            if (state != null && !state.IsValid)
                state = profile.idle;

            if (state != null && state.IsValid)
            {
                renderer.sharedMaterials = new[] {
                    state.frontMaterial, state.backMaterial, state.sideMaterial
                };
                sprite = state.sprite;
                try
                {
                    GenerateMesh();
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[SpriteTo3D] GenerateMesh failed for '{state.name}': {e.Message}");
                }
                return;
            }
        }

        bool hasWalkMaterials = walking && walkFrontMaterial != null
            && walkBackMaterial != null && walkSideMaterial != null;

        renderer.sharedMaterials = hasWalkMaterials
            ? new Material[] { walkFrontMaterial, walkBackMaterial, walkSideMaterial }
            : new Material[] { frontMaterial, backMaterial, sideMaterial };

        if (walking && walkSprite != null)
        {
            sprite = walkSprite;
            GenerateMesh();
        }
        else if (idleSprite != null)
        {
            sprite = idleSprite;
            GenerateMesh();
        }
    }

    void OnEnable() => GenerateMesh();
    void OnValidate() => GenerateMesh();

    void GenerateMesh()
    {
        if (sprite == null) return;

        Mesh mesh = new Mesh();
        List<Vector3> verts = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();

        // FRONT + BACK from sprite mesh
        Vector2[] spriteVerts = sprite.vertices;
        ushort[] spriteTris = sprite.triangles;
        Vector2[] spriteUVs = sprite.uv;

        int frontStart = verts.Count;
        for (int i = 0; i < spriteVerts.Length; i++)
        {
            verts.Add(new Vector3(spriteVerts[i].x, spriteVerts[i].y, 0));
            uvs.Add(spriteUVs[i]);
        }
        int[] frontTris = new int[spriteTris.Length];
        for (int i = 0; i < spriteTris.Length; i++)
            frontTris[i] = frontStart + spriteTris[i];

        int backStart = verts.Count;
        for (int i = 0; i < spriteVerts.Length; i++)
        {
            verts.Add(new Vector3(spriteVerts[i].x, spriteVerts[i].y, thickness));
            uvs.Add(spriteUVs[i]);
        }
        int[] backTris = new int[spriteTris.Length];
        for (int i = 0; i < spriteTris.Length; i++)
            backTris[i] = backStart + spriteTris[i];

        // SIDES using physics shape outline
        List<int> sideTris = new List<int>();
        int shapeCount = sprite.GetPhysicsShapeCount();
        for (int s = 0; s < shapeCount; s++)
        {
            List<Vector2> shape = new List<Vector2>();
            sprite.GetPhysicsShape(s, shape);

            for (int i = 0; i < shape.Count; i++)
            {
                int next = (i + 1) % shape.Count;

                Vector3 v0 = new Vector3(shape[i].x, shape[i].y, 0);
                Vector3 v1 = new Vector3(shape[next].x, shape[next].y, 0);
                Vector3 v2 = new Vector3(shape[next].x, shape[next].y, thickness);
                Vector3 v3 = new Vector3(shape[i].x, shape[i].y, thickness);

                int baseIndex = verts.Count;
                verts.AddRange(new[] { v0, v1, v2, v3 });
                uvs.AddRange(new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up });

                sideTris.Add(baseIndex);
                sideTris.Add(baseIndex + 1);
                sideTris.Add(baseIndex + 2);

                sideTris.Add(baseIndex);
                sideTris.Add(baseIndex + 2);
                sideTris.Add(baseIndex + 3);
            }
        }

        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.subMeshCount = 3;
        mesh.SetTriangles(frontTris, 0);
        mesh.SetTriangles(backTris, 1);
        mesh.SetTriangles(sideTris, 2);
        mesh.RecalculateNormals();

        GetComponent<MeshFilter>().sharedMesh = mesh;
    }
}
