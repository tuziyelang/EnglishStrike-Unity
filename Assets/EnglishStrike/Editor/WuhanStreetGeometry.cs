using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

namespace EnglishStrike.Editor
{
    public static partial class WuhanStreetLook
    {
        static Material Surface(string name, Color color, float metal, float smooth)
        {
            var mat = Material(name);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metal);
            mat.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void BuildStreetscape(Transform street, Transform root)
        {
            var existing = street.Find("Asphalt surface").GetComponent<MeshRenderer>();
            var road = Material("Photographic asphalt", existing.sharedMaterial);
            road.SetTexture("_BaseMap", Texture("road-diff.jpg"));
            road.SetTexture("_BumpMap", Texture("road-nor_gl.jpg", true, true));
            var packed = Texture("Road Surface.png", false, true);
            road.SetTexture("_MetallicGlossMap", packed);
            road.SetTexture("_OcclusionMap", packed);
            road.SetFloat("_OcclusionStrength", .32f);
            road.SetFloat("_BumpScale", .69f);
            road.SetFloat("_Smoothness", .80f);
            road.SetFloat("_Metallic", 0);
            road.SetColor("_BaseColor", new Color(.83f, .86f, .89f));
            road.SetTextureScale("_BaseMap", new Vector2(9.08f, 47));
            road.EnableKeyword("_NORMALMAP");
            road.EnableKeyword("_METALLICSPECGLOSSMAP");
            road.EnableKeyword("_OCCLUSIONMAP");
            existing.sharedMaterial = road;
            EditorUtility.SetDirty(road);

            var paint = Surface("Weathered thermoplastic", new Color(.73f, .73f, .66f), 0, .23f);
            paint.SetTexture("_BaseMap", Texture("WeatheredPaint.png"));
            paint.SetFloat("_AlphaClip", 1);
            paint.SetFloat("_Cutoff", .48f);
            paint.EnableKeyword("_ALPHATEST_ON");
            paint.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(paint);
            var yellow = Material("Weathered yellow centre markings", paint);
            yellow.SetColor("_BaseColor", new Color(.76f, .55f, .18f));
            EditorUtility.SetDirty(yellow);
            foreach (Transform piece in street)
            {
                var renderer = piece.GetComponent<MeshRenderer>();
                if (!renderer) continue;
                if (piece.name == "Centre dash")
                {
                    renderer.sharedMaterial = yellow;
                    piece.localScale = Vector3.Scale(piece.localScale, new Vector3(1.45f, 1, 1));
                }
                if (piece.name == "Crosswalk" || piece.name == "Edge paint") renderer.sharedMaterial = paint;
            }
            var tar = Surface("Asphalt repairs", new Color(.113f, .115f, .113f), 0, .25f);
            var iron = Surface("Street cast iron", new Color(.19f, .177f, .155f), .64f, .26f);
            var dark = Surface("Drain recess", new Color(.031f, .032f, .028f), 0, .20f);
            var metal = Surface("Weathered galvanized steel", new Color(.54f, .56f, .53f), .44f, .39f);
            var beige = Surface("Powder coated hardware", new Color(.60f, .597f, .55f), .20f, .29f);
            var brown = Surface("Dark finish joinery", new Color(.23f, .21f, .177f), .31f, .33f);
            var striped = Surface("Dark green awning", new Color(.15f, .23f, .205f), 0, .28f);
            var curbParts = new StreetMesh(root, "Curbs, cast iron drainage and road repairs");
            foreach (float z in new[] { -21.6f, -3.6f, 19.9f, 38.6f, 58.65f })
                for (int i = 0; i < 15; i++)
                    curbParts.Beam(new Vector3(i * 1.25f - 9.25f, .012f, z + Mathf.Sin(i * .68f) * .082f),
                        new Vector3((i+1) * 1.25f - 9.25f, .012f, z + Mathf.Sin((i+1) * .68f) * .082f), .029f, .006f, tar);
            var structures = new StreetMesh(root, "Shopfront fixtures, balcony railings and street furniture");
            foreach (int side in new[] { -1, 1 })
            {
                foreach (float z in new[] { -23f, 1f, 25f, 48f })
                {
                    float x = side * 9.70f;
                    curbParts.Box(new Vector3(x, .022f, z), new Vector3(.49f, .027f, .82f), dark);
                    for (int i = -5; i <= 5; i++)
                        curbParts.Box(new Vector3(x, .041f, z + .068f * i), new Vector3(.50f, .020f, .035f), iron);
                }
                foreach (float z in new[] { -26f, -9f, 8f, 31f, 48f })
                {
                    curbParts.Box(new Vector3(side * 6.79f, .017f, z), new Vector3(.083f, .009f, 4.8f), paint);
                    curbParts.Box(new Vector3(side * 8.18f, .018f, z - 2.4f), new Vector3(2.8f, .009f, .078f), paint);
                }
                var facades = street.Cast<Transform>().Where(t => t.gameObject.activeInHierarchy &&
                    t.name.StartsWith("building_", StringComparison.Ordinal) && Mathf.Sign(t.position.x) == side)
                    .OrderBy(t => t.position.z).ToArray();
                for (int i = 0; i < facades.Length; i++)
                {
                    var facade = facades[i];
                    float z = facade.position.z;
                    float x = facade.position.x - side * .50f;
                    var trims = facade.GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials)
                        .FirstOrDefault(m => m && m.name.Contains("plaster"));
                    if (trims && i % 3 != 1)
                    {
                        var tint = Material("Facade palette " + side + " " + i % 4, trims);
                        tint.SetColor("_BaseColor", i % 2 == 0 ? new Color(.77f, .82f, .83f) : new Color(.91f, .92f, .85f));
                        EditorUtility.SetDirty(tint);
                        foreach (var mesh in facade.GetComponentsInChildren<Renderer>())
                        {
                            var slots = mesh.sharedMaterials;
                            for (int j = 0; j < slots.Length; j++) if (slots[j] == trims) slots[j] = tint;
                            mesh.sharedMaterials = slots;
                        }
                    }
                    float acZ = z + (i % 2 == 0 ? 2.55f : -2.32f);
                    float y = 3.72f + .14f * (i % 3);
                    structures.Box(new Vector3(x, y, acZ), new Vector3(.31f, .43f, .78f), beige);
                    for (int vent = -5; vent <= 5; vent++)
                        structures.Box(new Vector3(x - side * .162f, y + vent * .032f, acZ), new Vector3(.015f, .012f, .60f), dark);
                    foreach (float offset in new[] { -.28f, .28f })
                    {
                        var anchor = new Vector3(x + side * .28f, y - .55f, acZ + offset);
                        structures.Beam(new Vector3(x - side * .18f, y - .224f, acZ + offset),
                            anchor, .032f, .043f, metal);
                    }
                    structures.Beam(new Vector3(x, y + .13f, acZ + .37f),
                        new Vector3(x + side * .32f, y + .27f, acZ + .76f), .035f, .031f, brown);
                    if (i % 3 == 1)
                    {
                        float deck = 5.40f;
                        structures.Box(new Vector3(x - side * .28f, deck, z), new Vector3(1.14f, .15f, 2.85f), beige);
                        for (int bar = -7; bar <= 7; bar++)
                            structures.Box(new Vector3(x - side * .82f, deck + .48f, z + bar * .19f),
                                new Vector3(.032f, .90f, .027f), brown);
                        structures.Box(new Vector3(x - side * .82f, deck + .95f, z), new Vector3(.052f, .045f, 2.84f), brown);
                    }
                    if (i % 4 == 0 || i % 4 == 2)
                    {
                        float shadeZ = z + .20f;
                        var tilt = Quaternion.Euler(0, 0, side * 11);
                        structures.Box(new Vector3(x - side * .50f, 2.85f, shadeZ),
                            new Vector3(1.36f, .087f, 2.90f), striped, tilt);
                        structures.Box(new Vector3(x - side * 1.16f, 2.65f, shadeZ), new Vector3(.049f, .17f, 2.90f), striped);
                        foreach (float offset in new[] { -1.25f, 1.25f })
                            structures.Beam(new Vector3(x - side * 1.10f, 2.72f, shadeZ + offset),
                                new Vector3(x + side * .35f, 2.45f, shadeZ + offset), .049f, .041f, brown);
                        var sign = Surface("Street sign " + (i + (side > 0 ? 1 : 0)) % 4, Color.white, 0, .26f);
                        sign.SetTexture("_BaseMap", Texture("Sign" + (i + (side > 0 ? 1 : 0)) % 4 + ".png"));
                        EditorUtility.SetDirty(sign);
                        var board = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        board.name = "武汉街坊店招";
                        board.transform.SetParent(root);
                        board.transform.SetPositionAndRotation(new Vector3(x - side * .095f, 3.20f, shadeZ),
                            Quaternion.Euler(0, side * 90, 0));
                        board.transform.localScale = new Vector3(2.55f, .56f, 1);
                        board.GetComponent<MeshRenderer>().sharedMaterial = sign;
                        UnityEngine.Object.DestroyImmediate(board.GetComponent<Collider>());
                        structures.Box(new Vector3(x - side * .055f, 3.20f, shadeZ), new Vector3(.07f, .60f, 2.60f), brown);
                    }
                }
            }
            curbParts.Save();
            structures.Save();
        }

        sealed class StreetMesh
        {
            readonly Transform root;
            readonly string name;
            readonly Dictionary<Material, List<CombineInstance>> parts = new();
            static Mesh cube;
            public StreetMesh(Transform root, string name) { this.root = root; this.name = name; }

            public void Box(Vector3 center, Vector3 dimensions, Material material, Quaternion rotation = default)
            {
                if (!cube)
                {
                    var temporary = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cube = temporary.GetComponent<MeshFilter>().sharedMesh;
                    UnityEngine.Object.DestroyImmediate(temporary);
                }
                if (!parts.TryGetValue(material, out var batch)) parts.Add(material, batch = new List<CombineInstance>());
                batch.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(center,
                    rotation == default ? Quaternion.identity : rotation, dimensions) });
            }

            public void Beam(Vector3 from, Vector3 to, float width, float height, Material material)
            {
                Vector3 delta = to - from;
                Box((from + to) * .5f, new Vector3(width, height, delta.magnitude), material, Quaternion.LookRotation(delta));
            }

            public void Save()
            {
                var holder = new GameObject(name).transform;
                holder.SetParent(root, false);
                int index = 0;
                foreach (var batch in parts)
                {
                    var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                    mesh.CombineMeshes(batch.Value.ToArray(), true);
                    var obj = new GameObject(batch.Key.name, typeof(MeshFilter), typeof(MeshRenderer));
                    obj.transform.SetParent(holder, false);
                    obj.GetComponent<MeshFilter>().sharedMesh = SaveAsset(mesh, Art + name + " " + index++ + ".asset");
                    obj.GetComponent<MeshRenderer>().sharedMaterial = batch.Key;
                    obj.isStatic = true;
                }
            }
        }
    }
}
