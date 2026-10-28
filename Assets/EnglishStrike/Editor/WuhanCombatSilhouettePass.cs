using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Editor
{
    /// <summary>
    /// Visual-only beveled armour for existing robot and first-person XR24
    /// model roots. No colliders, animation changes, weapon muzzles, hit logic,
    /// NavMesh or UI changes. Shared persistent meshes keep the mobile footprint
    /// predictable; each generated panel is less blocky than a primitive cube.
    /// </summary>
    public static class WuhanCombatSilhouettePass
    {
        const string Path = "Assets/EnglishStrike/Generated/WuhanLookDev/";
        const string DetailName = "Wuhan_Bevelled_Combat_Shell";
        public const string ImportedSentryName = "Wuhan_Sentry_A1_ImportedMesh";
        public const string ImportedSentryAsset = "Assets/EnglishStrike/ArtSource/Combat/ES_Sentry_A1.obj";
        public const string ImportedDroneName = "Wuhan_Drone_A1_ImportedMesh";
        public const string ImportedDroneAsset = "Assets/EnglishStrike/ArtSource/Combat/ES_Drone_A1.obj";
        public const string ImportedXR24Name = "Wuhan_XR24_A1_ImportedMesh";
        public const string ImportedXR24Asset = "Assets/EnglishStrike/ArtSource/Combat/ES_XR24_A1.obj";
        // Per-build cache avoids generating a new mesh for every repeated robot.
        static readonly Dictionary<string, Mesh> SharedMeshes =
            new Dictionary<string, Mesh>(StringComparer.Ordinal);

        static Material Mat(string name)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Path + name + ".mat");
            if (!mat) throw new InvalidOperationException("Wuhan material missing: " + name);
            return mat;
        }

        public static void Build()
        {
            // Repeated editor generation must restore hidden legacy renderers
            // before replacing the previous imported model.
            RestoreImportedVisuals();
            SharedMeshes.Clear();
            var armor = Mat("Metal_Dark");
            var panel = Mat("Stone_Edge");
            var accent = Mat("Robot_Visor_Red");
            var gold = Mat("Tower_GlazedGold");
            int robotCount = 0, weaponCount = 0;
            foreach (var robot in UnityEngine.Object.FindObjectsByType<EnglishStrike.EnemyBrain>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!robot || !robot.visual) continue;
                Transform shell = Fresh(robot.visual);
                shell.gameObject.layer = 10;
                if (robot.kind == EnglishStrike.EnemyBrain.Kind.Drone)
                {
                    Drone(shell, armor, panel, accent);
                    TryReplaceSourceVisual(robot.visual, ImportedDroneAsset, ImportedDroneName, 10);
                }
                else
                {
                    Sentry(shell, armor, panel, accent);
                    TryReplaceSentryPrimitiveVisual(robot);
                }
                robotCount++;
            }
            foreach (var weapon in UnityEngine.Object.FindObjectsByType<EnglishStrike.Weapon>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!weapon || !weapon.model) continue;
                Transform shell = Fresh(weapon.model);
                shell.gameObject.layer = 9;
                Rifle(shell, armor, panel, gold);
                // The Weapon component and its Muzzle transform remain intact.
                TryReplaceSourceVisual(weapon.model, ImportedXR24Asset, ImportedXR24Name, 9);
                weaponCount++;
            }
            Debug.Log("ES_WUHAN_COMBAT_SHELL: " + robotCount +
                " robots and " + weaponCount + " XR24 models decorated (no collider).");
        }

        /// <summary>
        /// Optional authored OBJ model (2,328 source triangles, 54 mesh groups).
        /// It is stored in GitHub and imported by Unity as a real mesh asset,
        /// unlike the Editor-generated prefab placeholders. No collider/AI logic.
        /// </summary>
        static bool TryReplaceSentryPrimitiveVisual(EnglishStrike.EnemyBrain robot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ImportedSentryAsset);
            if (!prefab) { Debug.LogWarning("ES_WUHAN_SENTRY: imported OBJ unavailable; keeping bevelled fallback."); return false; }
            var model = PrefabUtility.InstantiatePrefab(prefab, robot.visual) as GameObject;
            if (!model) { Debug.LogWarning("ES_WUHAN_SENTRY: OBJ instantiation failed; keeping bevelled fallback."); return false; }

            model.name = ImportedSentryName;
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0)
            {
                UnityEngine.Object.DestroyImmediate(model);
                Debug.LogWarning("ES_WUHAN_SENTRY: imported OBJ has no renderers; keeping old robot.");
                return false;
            }
            var cyan = EnsureSignalMaterial();
            var ceramic = Mat("Stone_Pavement");
            var dark = Mat("Metal_Dark");
            var joints = Mat("Stone_Edge");
            var orange = Mat("Warm_Light");

            foreach (var renderer in renderers)
            {
                var previousMaterials = renderer.sharedMaterials;
                var mapped = new Material[previousMaterials.Length];
                for (int m = 0; m < previousMaterials.Length; m++)
                {
                    string importedName = previousMaterials[m] ? previousMaterials[m].name : "";
                    mapped[m] = MapSentryMaterial(importedName, renderer.gameObject.name,
                        ceramic, dark, joints, cyan, orange);
                }
                renderer.sharedMaterials = mapped;
                // visual children are not targets: keep their gameplay hit-boxes
                // in ProjectBuilder/EnemyBrain; this is only a presentation swap.
            }
            foreach (var renderer in robot.visual.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer || renderer.transform.IsChildOf(model.transform)) continue;
                renderer.enabled = false; // baseline preserved by EnglishTarget.Bind
            }
            return true;
        }

        /// <summary>
        /// Replaces only the visible mesh geometry. Muzzle, hitboxes, AI and
        /// firing/recoil/ADS scripts stay in the pre-existing model hierarchy.
        /// A missing importer or an empty OBJ leaves the bevelled fallback visible.
        /// </summary>
        static bool TryReplaceSourceVisual(Transform visual, string path, string importedName, int layer)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab)
            {
                Debug.LogWarning("ES_WUHAN_IMPORT: " + path + " missing, using bevelled fallback.");
                return false;
            }
            var model = PrefabUtility.InstantiatePrefab(prefab, visual) as GameObject;
            if (!model) return false;
            model.name = importedName;
            // The authored XR24 mesh extends ~8 cm past the original prototype
            // muzzle attachment. Move only the VISUAL geometry back by that
            // amount; keep Weapon.muzzle, recoil, traces and hit logic unchanged.
            model.transform.localPosition = path == ImportedXR24Asset
                ? new Vector3(0, 0, -.08f) : Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            var renderers = model.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0)
            {
                UnityEngine.Object.DestroyImmediate(model);
                Debug.LogWarning("ES_WUHAN_IMPORT: " + path + " imported with no renderable mesh.");
                return false;
            }
            // Never let mesh import options accidentally create a replacement
            // enemy hit-box or weapon obstruction. Physics stays on existing
            // EnemyBrain and Weapon components.
            foreach (var collider in model.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(collider);
            var cyan = EnsureSignalMaterial();
            var ceramic = Mat("Stone_Pavement");
            var dark = Mat("Metal_Dark");
            var joints = Mat("Stone_Edge");
            var orange = Mat("Warm_Light");

            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = layer;
            foreach (var renderer in renderers)
            {
                var previous = renderer.sharedMaterials;
                var replacements = new Material[previous.Length];
                for (int i = 0; i < previous.Length; i++)
                {
                    string src = previous[i] ? previous[i].name : "";
                    replacements[i] = MapSentryMaterial(src, renderer.gameObject.name,
                        ceramic, dark, joints, cyan, orange);
                }
                renderer.sharedMaterials = replacements;
            }
            // Prevent old graybox cubes and placeholder armor from clipping
            // through the imported mesh. These are only MeshRenderers: the
            // gameplay Collider and the ParticleSystem muzzle flash remain.
            foreach (var renderer in visual.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer && !renderer.transform.IsChildOf(model.transform))
                    renderer.enabled = false;
            return true;
        }

        static Material MapSentryMaterial(string material, string groupName,
            Material ceramic, Material dark, Material joints, Material cyan, Material orange)
        {
            string semantic = material;
            if (string.IsNullOrEmpty(semantic) || semantic == "Default-Material")
            {
                // OBJ importers may not preserve source .mtl names; stable group
                // names offer a visual-only fallback.
                semantic = groupName.IndexOf("Cyan", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    groupName.IndexOf("Energy", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    groupName.IndexOf("Optic", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    groupName.IndexOf("LightTube", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    groupName.IndexOf("Visor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    groupName.IndexOf("Signal", StringComparison.OrdinalIgnoreCase) >= 0
                    ? "signal_cyan"
                    : groupName.IndexOf("Orange", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    groupName.IndexOf("Amber", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    groupName.IndexOf("Status", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    groupName.IndexOf("Knee_Signal", StringComparison.OrdinalIgnoreCase) >= 0
                    ? "signal_orange"
                    : groupName.IndexOf("Ceramic", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    groupName.IndexOf("Plate", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    groupName.IndexOf("Canopy", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    groupName.IndexOf("Winglet", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    groupName.IndexOf("Cap", StringComparison.OrdinalIgnoreCase) >= 0
                    ? "ceramic_light" : "alloy_dark";
            }
            semantic = semantic.ToLowerInvariant();
            if (semantic.Contains("signal_cyan")) return cyan;
            if (semantic.Contains("signal_orange")) return orange;
            if (semantic.Contains("ceramic_light")) return ceramic;
            if (semantic.Contains("joint_dark")) return joints;
            return dark;
        }

        static Material EnsureSignalMaterial()
        {
            string path = Path + "Sentry_Signal_Cyan.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            if (!shader) throw new InvalidOperationException("Missing shader for Sentry signal.");
            material = new Material(shader) { name = "Sentry_Signal_Cyan" };
            var color = new Color(.05f, .62f, .71f);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            else if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_EmissionColor"))
            {
                material.SetColor("_EmissionColor", color * 1.3f);
                material.EnableKeyword("_EMISSION");
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        public static int RestoreImportedVisuals()
        {
            int restored = 0;
            foreach (var robot in UnityEngine.Object.FindObjectsByType<EnglishStrike.EnemyBrain>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!robot || !robot.visual) continue;
                restored += RestoreRoot(robot.visual, ImportedSentryName);
                restored += RestoreRoot(robot.visual, ImportedDroneName);
            }
            foreach (var weapon in UnityEngine.Object.FindObjectsByType<EnglishStrike.Weapon>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (weapon && weapon.model)
                    restored += RestoreRoot(weapon.model, ImportedXR24Name);
            return restored;
        }

        static int RestoreRoot(Transform root, string importedName)
        {
            var imported = root.Find(importedName);
            if (!imported) return 0;
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer && !renderer.transform.IsChildOf(imported))
                    renderer.enabled = true;
            UnityEngine.Object.DestroyImmediate(imported.gameObject);
            return 1;
        }

        static Transform Fresh(Transform parent)
        {
            var existing = parent.Find(DetailName);
            if (existing) UnityEngine.Object.DestroyImmediate(existing.gameObject);
            var go = new GameObject(DetailName);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static void Add(string name, Transform root, Vector3 center, Vector3 size,
            float bevel, Material mat, int layer)
        {
            // Mesh is saved once per semantic shape and shared by all robots.
            string key = name + "_" +
                Mathf.RoundToInt(size.x * 1000) + "_" +
                Mathf.RoundToInt(size.y * 1000) + "_" +
                Mathf.RoundToInt(size.z * 1000) + "_" +
                Mathf.RoundToInt(bevel * 1000);
            string file = Path + "Armor_" + key + ".asset";
            if (!SharedMeshes.TryGetValue(key, out var mesh))
            {
                var generated = BeveledBlock(size, bevel);
                generated.name = key;
                mesh = AssetDatabase.LoadAssetAtPath<Mesh>(file);
                if (mesh)
                {
                    EditorUtility.CopySerialized(generated, mesh);
                    UnityEngine.Object.DestroyImmediate(generated);
                    EditorUtility.SetDirty(mesh);
                }
                else
                {
                    mesh = generated;
                    AssetDatabase.CreateAsset(mesh, file);
                }
                SharedMeshes.Add(key, mesh);
            }
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root, false);
            go.transform.localPosition = center;
            go.layer = layer;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        /// <summary>
        /// Eight-point extruded chamfer plan, with capped top/bottom and
        /// smooth bevels. The shape is centered at origin and takes meters.
        /// </summary>
        public static Mesh BeveledBlock(Vector3 size, float bevel)
        {
            if (size.x <= 0 || size.y <= 0 || size.z <= 0)
                throw new ArgumentOutOfRangeException(nameof(size));
            float halfX = size.x * .5f, halfY = size.y * .5f, halfZ = size.z * .5f;
            float b = Mathf.Clamp(bevel, .001f,
                Mathf.Min(halfX, halfZ) * .75f);
            var outline = new Vector2[]
            {
                new Vector2(halfX, halfZ - b),
                new Vector2(halfX - b, halfZ),
                new Vector2(-halfX + b, halfZ),
                new Vector2(-halfX, halfZ - b),
                new Vector2(-halfX, -halfZ + b),
                new Vector2(-halfX + b, -halfZ),
                new Vector2(halfX - b, -halfZ),
                new Vector2(halfX, -halfZ + b)
            };
            // Each side has its own normals for readable crisp hard-surface
            // facets, while corners are trimmed (not a raw 90-degree box).
            var verts = new Vector3[8 * 4 + 8 * 2];
            var normals = new Vector3[verts.Length];
            var uv = new Vector2[verts.Length];
            var triangles = new int[8 * 6 + 6 * 3 * 2];
            int t = 0;
            for (int i = 0; i < 8; i++)
            {
                int next = (i + 1) % 8, start = i * 4;
                Vector2 a = outline[i], c = outline[next];
                var outward = new Vector3(c.y - a.y, 0, a.x - c.x).normalized;
                verts[start] = new Vector3(a.x, -halfY, a.y);
                verts[start + 1] = new Vector3(c.x, -halfY, c.y);
                verts[start + 2] = new Vector3(c.x, halfY, c.y);
                verts[start + 3] = new Vector3(a.x, halfY, a.y);
                for (int v = 0; v < 4; v++) normals[start + v] = outward;
                uv[start] = Vector2.zero; uv[start + 1] = Vector2.right;
                uv[start + 2] = Vector2.one; uv[start + 3] = Vector2.up;
                // Outline travels counterclockwise when viewed from +Y
                // (-Z in front), so side winding is outward.
                triangles[t++] = start; triangles[t++] = start + 2; triangles[t++] = start + 1;
                triangles[t++] = start; triangles[t++] = start + 3; triangles[t++] = start + 2;
            }
            for (int i = 0; i < 8; i++)
            {
                Vector2 v = outline[i];
                int bottom = 32 + i, top = 40 + i;
                verts[bottom] = new Vector3(v.x, -halfY, v.y);
                verts[top] = new Vector3(v.x, halfY, v.y);
                normals[bottom] = Vector3.down;
                normals[top] = Vector3.up;
                uv[bottom] = uv[top] = new Vector2(v.x / size.x + .5f, v.y / size.z + .5f);
            }
            for (int i = 1; i <= 6; i++)
            {
                // Index 0 fan: top faces +Y; bottom faces -Y.
                triangles[t++] = 40; triangles[t++] = 40 + i + 1; triangles[t++] = 40 + i;
                triangles[t++] = 32; triangles[t++] = 32 + i; triangles[t++] = 32 + i + 1;
            }
            var mesh = new Mesh { name = "Wuhan_BeveledPanel" };
            mesh.vertices = verts; mesh.normals = normals;
            mesh.uv = uv; mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Sentry(Transform root, Material armor, Material panel, Material accent)
        {
            Add("Helmet_Crown", root, new Vector3(0, 2.06f, .008f),
                new Vector3(.365f, .27f, .32f), .075f, armor, 10);
            Add("Helmet_FaceShield", root, new Vector3(0, 1.99f, .20f),
                new Vector3(.31f, .11f, .085f), .028f, accent, 10);
            Add("ShoulderPlate_L", root, new Vector3(-.425f, 1.68f, .027f),
                new Vector3(.31f, .24f, .41f), .07f, panel, 10);
            Add("ShoulderPlate_R", root, new Vector3(.425f, 1.68f, .027f),
                new Vector3(.31f, .24f, .41f), .07f, panel, 10);
            Add("Chest_Carapace", root, new Vector3(0, 1.52f, .235f),
                new Vector3(.56f, .41f, .19f), .075f, armor, 10);
            Add("PowerCell", root, new Vector3(0, 1.55f, .35f),
                new Vector3(.16f, .10f, .035f), .013f, accent, 10);
            for (int side = -1; side <= 1; side += 2)
            {
                Add("ForearmPlate_" + side, root,
                    new Vector3(side * .425f, 1.35f, .12f),
                    new Vector3(.20f, .44f, .17f), .045f, armor, 10);
                Add("ShinPlate_" + side, root,
                    new Vector3(side * .18f, .37f, .12f),
                    new Vector3(.20f, .45f, .15f), .046f, panel, 10);
                Add("KneeCap_" + side, root,
                    new Vector3(side * .18f, .72f, .135f),
                    new Vector3(.21f, .15f, .135f), .031f, armor, 10);
            }
        }

        static void Drone(Transform root, Material armor, Material panel, Material accent)
        {
            Add("Aerodynamic_Canopy", root, new Vector3(0, 2.03f, .03f),
                new Vector3(.58f, .22f, .72f), .13f, armor, 10);
            Add("Optical_Eye", root, new Vector3(0, 1.92f, .395f),
                new Vector3(.24f, .11f, .075f), .024f, accent, 10);
            for (int side = -1; side <= 1; side += 2)
                Add("Composite_Winglet_" + side, root,
                    new Vector3(side * .47f, 2.00f, 0),
                    new Vector3(.40f, .11f, .61f), .09f, panel, 10);
        }

        static void Rifle(Transform root, Material armor, Material panel, Material gold)
        {
            // Anchored to existing Weapon.model: recoil, reload animation, gun
            // muzzle and raycast all remain owned by the original Weapon.
            Add("XR24_Receiver", root, new Vector3(0, .013f, .01f),
                new Vector3(.145f, .148f, .35f), .032f, armor, 9);
            Add("XR24_Foregrip", root, new Vector3(0, -.062f, .245f),
                new Vector3(.12f, .11f, .26f), .032f, panel, 9);
            Add("XR24_Optic_Housing", root, new Vector3(0, .149f, -.045f),
                new Vector3(.10f, .085f, .115f), .026f, armor, 9);
            Add("XR24_MagazineShell", root, new Vector3(0, -.14f, .09f),
                new Vector3(.09f, .20f, .115f), .027f, panel, 9);
            Add("XR24_BarrelShroud", root, new Vector3(0, .003f, .35f),
                new Vector3(.13f, .13f, .18f), .032f, armor, 9);
            Add("XR24_SightMarker", root, new Vector3(0, .206f, -.045f),
                new Vector3(.032f, .012f, .024f), .006f, gold, 9);
        }
    }
}
