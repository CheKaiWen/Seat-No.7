using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SeatSeven.EditorTools
{
    /// <summary>Bakes editable native character assets and captures the actual meshes for visual review.</summary>
    public static class PassengerArtStudio
    {
        public const string ArtRoot = "Assets/SeatSevenArt/ChibiPassengers";
        public const string ReviewRoot = "ArtReview/ChibiPassengers";
        static readonly string[] Main = { "lin", "rosa", "hu", "may", "sam", "kenji", "mia", "bobo", "leo", "pip", "dan", "olga", "nora", "felix", "viv", "max", "conductor" };

        public static Kind KindFor(string id)
        {
            foreach (var level in Levels.All)
                foreach (var passenger in level.Passengers)
                    if (passenger.Id == id) return passenger.Kind;
            return Kind.Adult;
        }

        [MenuItem("Tools/Seat No.7/Characters/Render Previews")]
        public static void RenderPreviews() => RenderTo(CharacterBuilder.Chibi ? ReviewRoot : "ArtReview/AnimePassengers");

        static void RenderTo(string ReviewRoot)
        {
            Directory.CreateDirectory(ReviewRoot);
            // The first render only warms the shaders up, so the first traveller is drawn twice.
            foreach (string id in new[] { Main[0] }.Concat(Main))
            {
                var model = CharacterBuilder.Build(Cast.For(id), KindFor(id), id == "conductor");
                var rig = CharacterRuntime.Create(null, model);
                try
                {
                    Render(rig.Root.gameObject, rig, ReviewRoot + "/" + id + ".png", false);
                    if (id == "nora" || id == "viv" || id == "lin" || id == "rosa" || id == "mia" || id == "dan")
                        Render(rig.Root.gameObject, rig, ReviewRoot + "/" + id + "_portrait.png", true);
                }
                finally { UnityEngine.Object.DestroyImmediate(rig.Root.gameObject); }
                Debug.Log("SEAT7 ART PREVIEW " + id);
            }
            Debug.Log("SEAT7 ART PREVIEWS COMPLETE " + Path.GetFullPath(ReviewRoot));
        }

        [MenuItem("Tools/Seat No.7/Characters/Bake Passenger Models")]
        public static void BakeAll()
        {
            // The baked prefabs are the chibi cast.
            CharacterBuilder.Chibi = true;
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop play mode before baking character assets.");
            Directory.CreateDirectory(ArtRoot);
            Directory.CreateDirectory("Assets/Resources/ChibiPassengers");
            Directory.CreateDirectory(ReviewRoot);
            AssetDatabase.Refresh();
            var report = new List<string>();
            foreach (string id in Main.Concat(Cast.Extras))
            {
                Bake(id, KindFor(id), id == "conductor", report);
                File.WriteAllLines(ReviewRoot + "/bake-progress.txt", report);
            }
            // The background conductor and the title cast all use the same native assets as gameplay.
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            File.WriteAllLines(ReviewRoot + "/model-manifest.tsv", new[] { "Character\tKind\tVertices\tTriangles\tMeshRenderers\tExpressions\tPrefab" }.Concat(report));
            Debug.Log("SEAT7 ART BAKE COMPLETE: " + report.Count + " passenger prefabs.");
        }

        static void Bake(string id, Kind kind, bool standing, List<string> report)
        {
            var spec = Cast.For(id);
            var model = CharacterBuilder.Build(spec, kind, standing);
            string folder = ArtRoot + "/" + id;
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            var expressions = new Texture2D[Enum.GetValues(typeof(Face)).Length];
            for (int i = 0; i < expressions.Length; i++)
            {
                var face = (Face)i;
                string path = folder + "/" + id + "_" + face + ".png";
                var texture = new Texture2D(FacePainter.Size, FacePainter.Size, TextureFormat.RGBA32, false);
                texture.SetPixels32(FacePainter.Pixels(id, spec.Face, face));
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Trilinear;
                importer.mipmapEnabled = true;
                importer.maxTextureSize = 512;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
                expressions[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                FacePainter.Register(id, face, expressions[i]);
            }
            var rig = CharacterRuntime.Create(null, model);
            var owner = rig.Root.GetComponent<CharacterResourceOwner>();
            try
            {
                var replacements = new Dictionary<Material, Material>();
                foreach (var original in owner.Materials)
                {
                    string safeName = original.name.Substring(original.name.IndexOf('·') + 1).Trim();
                    string path = folder + "/" + safeName + ".mat";
                    var asset = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (asset == null)
                    {
                        asset = new Material(original);
                        AssetDatabase.CreateAsset(asset, path);
                    }
                    else EditorUtility.CopySerialized(original, asset);
                    if (safeName == "Face") asset.SetTexture("_BaseMap", expressions[(int)Face.Normal]);
                    replacements.Add(original, asset);
                }
                string meshPath = folder + "/" + id + "_Meshes.asset";
                var previous = AssetDatabase.LoadAllAssetsAtPath(meshPath).OfType<Mesh>().ToDictionary(x => x.name);
                int vertices = 0, triangles = 0;
                foreach (var filter in rig.Root.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh = filter.sharedMesh;
                    vertices += mesh.vertexCount;
                    triangles += (int)mesh.GetIndexCount(0) / 3;
                    if (previous.TryGetValue(mesh.name, out var asset)) EditorUtility.CopySerialized(mesh, asset);
                    else
                    {
                        asset = UnityEngine.Object.Instantiate(mesh);
                        asset.name = mesh.name;
                        if (!File.Exists(meshPath)) AssetDatabase.CreateAsset(asset, meshPath);
                        else AssetDatabase.AddObjectToAsset(asset, meshPath);
                    }
                    filter.sharedMesh = asset;
                }
                foreach (var renderer in rig.Root.GetComponentsInChildren<MeshRenderer>(true))
                    renderer.sharedMaterial = replacements[renderer.sharedMaterial];
                var data = rig.Root.gameObject.AddComponent<PassengerModelAsset>();
                data.CastId = id; data.Kind = kind; data.Standing = standing;
                data.Pose = rig.Pose; data.Head = rig.Head;
                data.ArmLeft = rig.ArmLeft; data.ArmRight = rig.ArmRight;
                data.LegLeft = rig.LegLeft; data.LegRight = rig.LegRight; data.Propeller = rig.Propeller;
                data.HeadY = rig.HeadY; data.HeadRadius = rig.HeadRadius; data.HeadTop = rig.HeadTop; data.HipHeight = rig.HipHeight;
                data.Face = replacements[rig.Face]; data.Skin = replacements[rig.Skin];
                data.Top = replacements[rig.Top]; data.Bottom = replacements[rig.Bottom];
                data.Expressions = expressions;
                rig.Root.name = "Seat7_" + id;
                string prefab = "Assets/Resources/" + PassengerModelAsset.ResourceKey(id, kind, standing) + ".prefab";
                UnityEngine.Object.DestroyImmediate(owner);
                PrefabUtility.SaveAsPrefabAsset(rig.Root.gameObject, prefab);
                report.Add($"{id}\t{kind}\t{vertices}\t{triangles}\t{rig.Root.GetComponentsInChildren<MeshRenderer>().Length}\t{expressions.Length}\t{prefab}");
                Debug.Log("SEAT7 ART BAKED " + id + ": " + triangles + " triangles");
            }
            finally
            {
                if (rig.Root != null) UnityEngine.Object.DestroyImmediate(rig.Root.gameObject);
            }
            AssetDatabase.SaveAssets();
        }

        static void Render(GameObject go, CharacterRig rig, string path, bool portrait)
        {
            var preview = new PreviewRenderUtility();
            bool previewBegun = false;
            Texture2D image = null;

            try
            {
                preview.AddSingleGO(UnityEngine.Object.Instantiate(go));
                var camera = preview.camera;
                int width = portrait ? 720 : 720, height = portrait ? 720 : 960;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Geo.Hex("252F43");
                camera.orthographic = true;
                float head = rig.HipHeight + rig.HeadY;
                var aim = portrait ? new Vector3(0f, head - 0.045f, 0.02f) : new Vector3(0f, rig.HipHeight + rig.HeadY * 0.28f, 0.13f);
                camera.orthographicSize = portrait ? rig.HeadRadius * 1.95f : (rig.HeadY + rig.HipHeight + 0.65f) * 0.56f;
                camera.transform.position = aim + new Vector3(1.35f, portrait ? 0.35f : 0.75f, 4.5f);
                camera.transform.LookAt(aim);
                camera.nearClipPlane = 0.01f; camera.farClipPlane = 30f;
                preview.lights[0].intensity = 1.0f;
                preview.lights[0].color = Geo.Hex("FFF0DC");
                preview.lights[0].transform.rotation = Quaternion.Euler(38f, 210f, 0f);
                preview.lights[1].intensity = 0.65f;
                preview.lights[1].color = Geo.Hex("BFD8FF");
                preview.lights[1].transform.rotation = Quaternion.Euler(330f, 40f, 0f);
                preview.ambientColor = new Color(0.45f, 0.45f, 0.5f);
                preview.BeginStaticPreview(new Rect(0, 0, width, height));
                previewBegun = true;
                preview.Render(true, false);
                image = preview.EndStaticPreview();
                previewBegun = false;
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally
            {
                if (previewBegun) preview.EndStaticPreview();


                if (image != null) UnityEngine.Object.DestroyImmediate(image);
                // Cleanup owns and destroys the object passed to AddSingleGO.
                preview.Cleanup();
            }
        }

        public static string ValidateRuntime()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<SeatGame>();
            if (game == null) throw new InvalidOperationException("SeatGame is not running.");
            var views = UnityEngine.Object.FindObjectsByType<PassengerView>();
            var prefabs = UnityEngine.Object.FindObjectsByType<PassengerModelAsset>();
            int missing = 0, pink = 0;
            foreach (var renderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>())
                foreach (var mat in renderer.sharedMaterials)
                    if (mat == null) missing++;
                    else if (mat.shader == null || mat.shader.name.Contains("InternalErrorShader")) pink++;
            foreach (var view in views) view.Express(Face.Happy, 0.5f);
            return $"frame={Time.frameCount}; passengers={views.Length}; nativeModels={prefabs.Length}; missingMaterials={missing}; errorShaders={pink}";
        }
    }
}
