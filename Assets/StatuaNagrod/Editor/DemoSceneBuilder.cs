using System.Collections.Generic;
using System.IO;
using StatuaNagrod.Demo;
using StatuaNagrod.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace StatuaNagrod.EditorTools
{
    // Tworzy scenę demo „StatuaDemo” w 3D: podłoga, postać gracza z prymitywów (chodzi WASD), statuy jako kapsuły,
    // kamera z góry, HUD z saldem i ekwipunkiem, okno statuy oraz EventSystem. Po podejściu do statuy pojawia się
    // podpowiedź, a klawisz E otwiera okno. Kapsułę statuy zastąpisz własnym modelem (Studio → Start → Dodaj do gry → Zamień model).
    //
    // Scena i sprite są plikami generowanymi: ponowne uruchomienie menu pyta, czy nadpisać scenę.
    // Dane (statuy, pule, nagrody) nie są ruszane.
    public static class DemoSceneBuilder
    {
        private const string DemoFolder = "Assets/StatuaNagrod/Demo";
        internal const string ScenesFolder = DemoFolder + "/Scenes";
        private const string ArtFolder = DemoFolder + "/Art";
        private const string ScenePath = ScenesFolder + "/StatuaDemo.unity";
        private const string SpritePath = ArtFolder + "/DemoKwadrat.png";

        private const string MainStatueName = "Statua_Testowa";
        private const string SecondStatueName = "Statua_Druga";
        private const string MaterialStatueName = "Statua_Materialow";

        [MenuItem("Tools/Statua Nagród/Utwórz scenę demo")]
        public static void Create()
        {
            StatueDefinition mainStatue = FindMainStatue();
            if (mainStatue == null)
            {
                EditorUtility.DisplayDialog(Loc.T("Statua Nagród"),
                    Loc.T("Nie znalazłam żadnej statuy z niepustą pulą.\n\nNajpierw użyj menu Tools → Statua Nagród → Utwórz przykładowe dane."), Loc.T("OK"));
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog(Loc.T("Statua Nagród"),
                    Loc.F("Scena demo już istnieje:\n{0}\n\nNadpisać ją nową? Zmiany wprowadzone ręcznie w tej scenie zostaną utracone.", ScenePath),
                    Loc.T("Nadpisz"), Loc.T("Anuluj")))
            {
                return;
            }

            // Tworzymy nową scenę zamiast zmieniać otwartą, więc najpierw pytamy o zapis niezapisanych zmian.
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EnsureFolder(ScenesFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateLight();
            CreateFloor();
            GameObject player = CreatePlayer3D(new Vector3(0f, 1f, -3f));
            CreateCamera3D(player.transform);

            var systems = new GameObject("Systemy statuy");
            var holder = systems.AddComponent<PlayerStateHolder>();
            AssignSeasons(holder);
            var lookup = systems.AddComponent<RewardLookup>();
            FillLookup(lookup);
            systems.AddComponent<StatueWindow>();

            var hudObject = new GameObject("DemoHud");
            var hud = hudObject.AddComponent<DemoHud>();
            SetReference(hud, "stateHolder", holder);
            SetReference(hud, "rewardLookup", lookup);
            FillTestMaterials(hud);
            FillTestBanners(hud);

            CreateStatue(mainStatue, new Vector3(4f, 1f, 2f), player.transform, holder, lookup);

            StatueDefinition secondStatue = FindStatueByName(SecondStatueName);
            if (secondStatue != null && secondStatue != mainStatue)
                CreateStatue(secondStatue, new Vector3(-4f, 1f, 2f), player.transform, holder, lookup);

            StatueDefinition materialStatue = FindStatueByName(MaterialStatueName);
            bool hasMaterialStatue = materialStatue != null && materialStatue != mainStatue && materialStatue != secondStatue;
            if (hasMaterialStatue)
                CreateStatue(materialStatue, new Vector3(0f, 1f, 7f), player.transform, holder, lookup);

            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();

            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            Selection.activeObject = sceneAsset;
            EditorGUIUtility.PingObject(sceneAsset);

            Debug.Log(Loc.F("Statua Nagród: scena demo gotowa: {0}\nStatua po prawej: {1}", ScenePath, mainStatue.name) +
                      (secondStatue != null && secondStatue != mainStatue
                          ? Loc.F("\nStatua po lewej: {0}", secondStatue.name)
                          : string.Empty) +
                      (hasMaterialStatue ? Loc.F("\nStatua w głębi (przyjmuje materiały): {0}", materialStatue.name) : string.Empty) +
                      Loc.T("\nNaciśnij Play, idź WASD do statuy i naciśnij E."));
        }

        // --- Obiekty sceny ---

        internal static void CreateCamera()
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);

            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.10f, 0.13f, 0.12f);
            cameraObject.AddComponent<AudioListener>();
        }

        private static void CreateLight()
        {
            var lightObject = new GameObject("Directional Light");
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1f;
        }

        private static void CreateFloor()
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Podloga";
            floor.transform.position = new Vector3(0f, -0.1f, 2f);
            floor.transform.localScale = new Vector3(40f, 0.2f, 40f);
        }

        // Prosta postać 3D z prymitywów: ciało, głowa, „nos” pokazujący, gdzie patrzy, i dwie nogi na biodrach (kołyszą się przy chodzie).
        // Kolidery są usunięte, bo statua liczy odległość pozycji, a postać nie ma fizyki.
        private static GameObject CreatePlayer3D(Vector3 position)
        {
            var player = new GameObject("Gracz");
            player.tag = "Player";
            player.transform.position = position;

            AddPart(player.transform, PrimitiveType.Capsule, "Cialo", new Vector3(0f, 0.15f, 0f), new Vector3(0.7f, 0.55f, 0.7f));
            AddPart(player.transform, PrimitiveType.Sphere, "Glowa", new Vector3(0f, 0.95f, 0f), new Vector3(0.45f, 0.45f, 0.45f));
            AddPart(player.transform, PrimitiveType.Cube, "Nos", new Vector3(0f, 0.95f, 0.25f), new Vector3(0.15f, 0.15f, 0.3f));
            Transform left = AddLeg(player.transform, "NogaLewa", -0.18f);
            Transform right = AddLeg(player.transform, "NogaPrawa", 0.18f);

            var controller = player.AddComponent<DemoPlayerController>();
            SetReference(controller, "legLeft", left);
            SetReference(controller, "legRight", right);
            return player;
        }

        private static Transform AddLeg(Transform parent, string name, float x)
        {
            var pivot = new GameObject(name);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = new Vector3(x, -0.35f, 0f);
            AddPart(pivot.transform, PrimitiveType.Capsule, "Noga", new Vector3(0f, -0.25f, 0f), new Vector3(0.2f, 0.3f, 0.2f));
            return pivot.transform;
        }

        private static void AddPart(Transform parent, PrimitiveType type, string name, Vector3 localPosition, Vector3 localScale)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null)
                Object.DestroyImmediate(collider);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
        }

        internal static void CreateCamera3D(Transform follow)
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = follow.position + new Vector3(0f, 9f, -8f);
            cameraObject.transform.rotation = Quaternion.Euler(50f, 0f, 0f);

            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.45f, 0.62f, 0.80f);
            cameraObject.AddComponent<AudioListener>();

            var followComponent = cameraObject.AddComponent<DemoCameraFollow>();
            SetReference(followComponent, "target", follow);
        }

        // Statua w scenie demo: domyślny model 3D (kapsuła), nazwa obiektu = nazwa statuy z danych.
        private static void CreateStatue(StatueDefinition statue, Vector3 position, Transform player, PlayerStateHolder holder, RewardLookup lookup)
        {
            GameObject go = StatueScenePlacer.CreateStatueObject(statue, false, position);
            var interactable = go.GetComponent<StatueInteractable>();
            SetReference(interactable, "player", player);
            SetReference(interactable, "stateHolder", holder);
            SetReference(interactable, "rewardLookup", lookup);
        }

        // Wpisuje do RewardLookup wszystkie nagrody z projektu, żeby ekwipunek pokazywał ich nazwy i kolory.
        internal static void FillLookup(RewardLookup lookup)
        {
            var rewards = new List<RewardDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:RewardDefinition"))
            {
                var reward = AssetDatabase.LoadAssetAtPath<RewardDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (reward != null)
                    rewards.Add(reward);
            }

            var serialized = new SerializedObject(lookup);
            SerializedProperty list = serialized.FindProperty("rewards");
            list.arraySize = rewards.Count;
            for (int i = 0; i < rewards.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = rewards[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // Podpina pierwszy katalog pór z projektu (jeśli jest) i ustawia pierwszą porę jako startową,
        // żeby przycisk „następna pora” w HUD od razu miał co przełączać.
        internal static void AssignSeasons(PlayerStateHolder holder)
        {
            SeasonCatalog catalog = null;
            foreach (string guid in AssetDatabase.FindAssets("t:SeasonCatalog"))
            {
                catalog = AssetDatabase.LoadAssetAtPath<SeasonCatalog>(AssetDatabase.GUIDToAssetPath(guid));
                if (catalog != null)
                    break;
            }
            if (catalog == null)
                return;

            var serialized = new SerializedObject(holder);
            serialized.FindProperty("seasonCatalog").objectReferenceValue = catalog;
            List<string> ids = catalog.Ids();
            if (ids.Count > 0)
                serialized.FindProperty("startingSeasonId").stringValue = ids[0];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // Wpisuje do HUD wszystkie materiały z projektu, żeby przycisk „+5 materiałów (test)” miał co dodawać.
        internal static void FillTestMaterials(DemoHud hud)
        {
            var materials = new List<MaterialDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:MaterialDefinition"))
            {
                var material = AssetDatabase.LoadAssetAtPath<MaterialDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (material != null)
                    materials.Add(material);
            }

            var serialized = new SerializedObject(hud);
            SerializedProperty list = serialized.FindProperty("testMaterials");
            list.arraySize = materials.Count;
            for (int i = 0; i < materials.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = materials[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // Wpisuje do HUD wszystkie bannery z projektu, żeby przycisk „Baner” mógł je przełączać.
        internal static void FillTestBanners(DemoHud hud)
        {
            var banners = new List<BannerDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:BannerDefinition"))
            {
                var banner = AssetDatabase.LoadAssetAtPath<BannerDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (banner != null)
                    banners.Add(banner);
            }

            var serialized = new SerializedObject(hud);
            SerializedProperty list = serialized.FindProperty("testBanners");
            list.arraySize = banners.Count;
            for (int i = 0; i < banners.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = banners[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void SetReference(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                Debug.LogError(Loc.F("Statua Nagród: komponent {0} nie ma pola „{1}”.", target.GetType().Name, field));
                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // --- Dane ---

        internal static StatueDefinition FindMainStatue()
        {
            StatueDefinition byName = FindStatueByName(MainStatueName);
            if (byName != null)
                return byName;

            foreach (string guid in AssetDatabase.FindAssets("t:StatueDefinition"))
            {
                var statue = AssetDatabase.LoadAssetAtPath<StatueDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (statue != null && statue.BasePool != null && !statue.BasePool.IsEmpty)
                    return statue;
            }
            return null;
        }

        internal static StatueDefinition FindStatueByName(string assetName)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:StatueDefinition"))
            {
                var statue = AssetDatabase.LoadAssetAtPath<StatueDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (statue != null && statue.name == assetName)
                    return statue;
            }
            return null;
        }

        // --- Pliki ---

        // Biały kwadrat 16×16 (16 pikseli = 1 jednostka). Tonujemy go kolorem w SpriteRenderer.
        internal static Sprite EnsureSquareSprite()
        {
            EnsureFolder(ArtFolder);

            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            if (existing != null)
                return existing;

            const int size = 16;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(255, 255, 255, 255);
            texture.SetPixels32(pixels);
            texture.Apply();

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            File.WriteAllBytes(Path.Combine(projectRoot, SpritePath), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(SpritePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = size;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            string child = path.Substring(slash + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, child);
        }
    }
}
