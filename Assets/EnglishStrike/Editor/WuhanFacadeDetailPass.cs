using System;
using UnityEditor;
using UnityEngine;

namespace EnglishStrike.Editor
{
    /// <summary>
    /// Art-only Wuhan shopping-street facade detail. Each repeatable bay uses
    /// 2-3 combined meshes rather than hundreds of independent cube renderers.
    /// This does not create collision, NavMesh geometry, GUI text or gameplay tags.
    /// </summary>
    public static class WuhanFacadeDetailPass
    {
        const string Output = "Assets/EnglishStrike/Generated/WuhanLookDev/";

        static Material Asset(string key)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Output + key + ".mat");
            if (!mat) throw new InvalidOperationException("Missing Wuhan material: " + key);
            return mat;
        }

        public static void Build(Transform visualRoot)
        {
            if (!visualRoot) throw new ArgumentNullException(nameof(visualRoot));
            var street = visualRoot.Find("Wuhan_Facade_StreetLevel");
            var blocks = visualRoot.Find("Wuhan_Distant_Urban_Canyon");
            if (!street || !blocks) throw new InvalidOperationException("Build Wuhan street and blocks first.");

            var trim = Asset("Facade_Warm_Trim");
            var stone = Asset("Stone_Edge");
            var metal = Asset("Metal_Dark");
            var glass = Asset("Shop_Window_Glass");
            var warmth = Asset("Warm_Light");

            int shops = 0;
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 8; i++)
            {
                var bay = street.Find("Facade_" + side + "_" + i);
                if (!bay) throw new InvalidOperationException("Missing Wuhan street facade " + side + ":" + i);
                var previous = bay.Find("Wuhan_Facade_Details");
                if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);

                var holder = new GameObject("Wuhan_Facade_Details").transform;
                holder.SetParent(bay, false);
                BuildBay(holder, i, side, trim, stone, metal, glass, warmth);
                shops++;
            }

            int roofs = 0;
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 10; i++)
            {
                var block = blocks.Find("CityBlock_" + side + "_" + i);
                if (!block) throw new InvalidOperationException("Missing backdrop block " + side + ":" + i);
                var previous = block.Find("Wuhan_Rooftop_Fittings");
                if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
                var holder = new GameObject("Wuhan_Rooftop_Fittings").transform;
                holder.SetParent(block, false);
                float height = 8f + ((i * 11 + 3) % 8) * 1.75f;
                BuildRoofDetails(holder, i, side, height, stone, metal, trim);
                roofs++;
            }
            Debug.Log("ES_WUHAN_FACADES: " + shops + " batched shop fronts, " + roofs + " batched rooftop details");
        }

        static void BuildBay(Transform holder, int index, int side,
            Material trim, Material stone, Material metal, Material glass, Material warm)
        {
            // Local Z runs along the street; local X points into the street at -side.
            float toward = -side;
            int variant = index % 4;
            var masonry = new WuhanStreetPolish.BoxMeshBatch();
            var steel = new WuhanStreetPolish.BoxMeshBatch();
            var light = new WuhanStreetPolish.BoxMeshBatch();

            // Shop door frames, staggered ground-floor reveals and old-style
            // cornice bands give bays depth rather than a uniform flat wall.
            masonry.AddBox(new Vector3(toward * .31f, 1.25f, -1.88f),
                new Vector3(.15f, 2.55f, .19f), Quaternion.identity);
            masonry.AddBox(new Vector3(toward * .31f, 1.25f, 1.88f),
                new Vector3(.15f, 2.55f, .19f), Quaternion.identity);
            masonry.AddBox(new Vector3(toward * .31f, 2.55f, 0),
                new Vector3(.15f, .16f, 3.9f), Quaternion.identity);
            masonry.AddBox(new Vector3(toward * .26f, 4.26f, 0),
                new Vector3(.33f, .18f, 4.9f), Quaternion.identity);
            for (int z = -2; z <= 2; z++)
            {
                masonry.AddBox(new Vector3(toward * .35f, 4.18f, z * .95f),
                    new Vector3(.22f, .11f, .27f), Quaternion.identity);
            }

            // Each shop gets a different shutter and glazing split.
            float doorZ = variant % 2 == 0 ? -1.03f : 1.03f;
            steel.AddBox(new Vector3(toward * .4f, 1.3f, doorZ - .57f),
                new Vector3(.09f, 2.25f, .095f), Quaternion.identity);
            steel.AddBox(new Vector3(toward * .4f, 1.3f, doorZ + .57f),
                new Vector3(.09f, 2.25f, .095f), Quaternion.identity);
            steel.AddBox(new Vector3(toward * .43f, 2.34f, doorZ),
                new Vector3(.07f, .10f, 1.18f), Quaternion.identity);
            for (int z = -2; z <= 2; z++)
                steel.AddBox(new Vector3(toward * .385f, 1.68f, z * .81f),
                    new Vector3(.13f, .05f, .08f), Quaternion.identity);

            // Horizontal blade louvers, air-conditioning grilles and cable
            // conduits add recognisable lived-in Chinese street detail.
            if (variant != 1)
            {
                steel.AddBox(new Vector3(toward * .52f, 3.8f, -1.43f),
                    new Vector3(.59f, .57f, .86f), Quaternion.identity);
                for (int blade = 0; blade < 5; blade++)
                    steel.AddBox(new Vector3(toward * .82f, 3.57f + blade * .11f, -1.43f),
                        new Vector3(.055f, .032f, .74f), Quaternion.identity);
            }
            else
            {
                // Recessed iron balcony, only on some facades.
                masonry.AddBox(new Vector3(toward * .61f, 3.38f, 0),
                    new Vector3(.75f, .12f, 3.54f), Quaternion.identity);
                steel.AddBox(new Vector3(toward * .98f, 3.79f, 0),
                    new Vector3(.10f, .08f, 3.53f), Quaternion.identity);
                for (int z = -4; z <= 4; z++)
                    steel.AddBox(new Vector3(toward * .98f, 3.61f, z * .4f),
                        new Vector3(.07f, .43f, .07f), Quaternion.identity);
            }

            // Shopfront signage strips intentionally have no unsupported
            // Chinese glyph rendering; proper Chinese texture atlases are a
            // separate font-license/accessibility task.
            for (int stripe = -2; stripe <= 2; stripe++)
            {
                float height = variant % 2 == 0 ? .075f : .105f;
                light.AddBox(new Vector3(toward * .39f, 2.93f, stripe * .76f),
                    new Vector3(.13f, height, .55f), Quaternion.identity);
            }
            light.AddBox(new Vector3(toward * .45f, 3.12f, 0),
                new Vector3(.11f, .05f, 3.98f), Quaternion.identity);

            AddMesh(holder, "Cornice_Stone", "ShopStone", index, side, masonry.Finish(), stone);
            AddMesh(holder, "Metal_Frames", "ShopMetal", index, side, steel.Finish(), metal);
            AddMesh(holder, "Signage_Light", "ShopLights", index, side, light.Finish(),
                variant == 3 ? trim : warm);
        }

        static void BuildRoofDetails(Transform holder, int index, int side, float height,
            Material stone, Material metal, Material warm)
        {
            var coping = new WuhanStreetPolish.BoxMeshBatch();
            var utilities = new WuhanStreetPolish.BoxMeshBatch();

            // Rooftop parapet with offset columns and water tanks, set behind
            // the playable wall boundary: non-interactive distant skyline.
            for (int z = -2; z <= 2; z++)
                coping.AddBox(new Vector3(-side * 3.7f, height + .35f, z * 1.25f),
                    new Vector3(.36f, .75f, .33f), Quaternion.identity);
            coping.AddBox(new Vector3(-side * 3.65f, height + .75f, 0),
                new Vector3(.32f, .13f, 6.15f), Quaternion.identity);

            int capacity = index % 3 == 0 ? 2 : 1;
            for (int tank = 0; tank < capacity; tank++)
            {
                float z = -1.75f + tank * 3.5f;
                utilities.AddBox(new Vector3(0, height + .85f, z),
                    new Vector3(1.25f, 1.4f, 1.2f), Quaternion.identity);
                utilities.AddBox(new Vector3(0, height + 1.59f, z),
                    new Vector3(1.38f, .13f, 1.32f), Quaternion.identity);
            }
            for (int i = -1; i <= 1; i++)
                utilities.AddBox(new Vector3(side * 1.8f, height + .27f, i * 1.6f),
                    new Vector3(.38f, .56f, .29f), Quaternion.identity);

            AddMesh(holder, "Roof_Parapet", "RoofStone", index, side, coping.Finish(), stone);
            AddMesh(holder, "Roof_HVAC", "RoofMetal", index, side, utilities.Finish(), metal);
        }

        static void AddMesh(Transform parent, string name, string key,
            int index, int side, Mesh source, Material material)
        {
            string path = Output + key + "_" + side + "_" + index + ".asset";
            var current = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            Mesh mesh;
            if (current)
            {
                EditorUtility.CopySerialized(source, current);
                UnityEngine.Object.DestroyImmediate(source);
                EditorUtility.SetDirty(current);
                mesh = current;
            }
            else
            {
                AssetDatabase.CreateAsset(source, path);
                mesh = source;
            }
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            go.isStatic = true;
        }
    }
}
