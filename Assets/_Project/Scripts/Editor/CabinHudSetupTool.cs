#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace GreenPig.EditorTools
{
    /// <summary>
    /// Tools > GreenPig > Setup Cabin HUD (정신력 바 · 칸 번호)
    /// Stage1_Tutorial의 Canvas/HUBPanel(정신력 바 10칸 + 칸 번호)을 그대로 복사해서
    /// Prefabs/UI/HUD.prefab을 만들고 Cabin 씬에 배치한다.
    /// SanityManager · CarNumberManager가 GameEvents(SanityChanged · CarEntered)를 구독하므로
    /// Cabin에서도 검표에서 이어받은 정신력과 이상현상 판정 결과가 바로 표시됨.
    /// 튜토리얼 HUD 디자인을 바꾼 뒤 다시 실행하면 프리팹 · Cabin 배치를 새로 만듦.
    /// </summary>
    public static class CabinHudSetupTool
    {
        const string TutorialScene = "Assets/_Project/Scenes/Stage1_Tutorial.unity";
        const string CabinScene = "Assets/_Project/Scenes/Cabin.unity";
        const string HudPrefabPath = "Assets/_Project/Prefabs/UI/HUD.prefab";
        const string HudName = "HUD";
        const string CarNumberSpriteDir = "Assets/_Project/Art/UI";

        [MenuItem("Tools/GreenPig/Setup Cabin HUD (정신력 바 · 칸 번호)")]
        public static void Setup()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // 1) 튜토리얼 HUD를 복사해서 프리팹 생성
            var tutorial = EditorSceneManager.OpenScene(TutorialScene, OpenSceneMode.Single);
            var srcCanvas = FindRoot(tutorial, "Canvas")?.GetComponent<Canvas>();
            var srcHub = srcCanvas != null ? srcCanvas.transform.Find("HUBPanel") : null;
            if (srcHub == null)
            {
                Debug.LogError("[GreenPig] Stage1_Tutorial에서 Canvas/HUBPanel을 찾지 못함");
                return;
            }

            var root = new GameObject(HudName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            EditorUtility.CopySerialized(srcCanvas, root.GetComponent<Canvas>());
            var srcScaler = srcCanvas.GetComponent<CanvasScaler>();
            if (srcScaler != null) EditorUtility.CopySerialized(srcScaler, root.GetComponent<CanvasScaler>());

            var hub = Object.Instantiate(srcHub.gameObject, root.transform, false);
            hub.name = srcHub.name;

            // 정신력 바: SanitySegment1 ~ 10 순서대로
            var sanity = root.AddComponent<SanityManager>();
            var bar = hub.transform.Find("SanityBar");
            sanity.sanitySegments = bar == null ? new Image[0] : bar.GetComponentsInChildren<Image>(true)
                .Where(i => i.transform != bar && i.name.StartsWith("SanitySegment"))
                .OrderBy(i => SegmentNumber(i.name))
                .ToArray();

            // 칸 번호: 튜토리얼에 등록된 칸별 이미지를 그대로 사용
            var carNumber = root.AddComponent<CarNumberManager>();
            var numberImage = hub.transform.Find("CarNumberImage");
            carNumber.carNumberImage = numberImage != null ? numberImage.GetComponent<Image>() : null;
            var numberText = hub.transform.Find("CarNumberText"); // 이미지가 없는 칸은 "N번 칸" 글자로 표시
            carNumber.carNumberText = numberText != null ? numberText.GetComponent<TMPro.TMP_Text>() : null;
            var srcCarNumber = Object.FindObjectsByType<CarNumberManager>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(c => c.gameObject.scene == tutorial);
            if (srcCarNumber != null && srcCarNumber.carSprites != null)
                carNumber.carSprites = (Sprite[])srcCarNumber.carSprites.Clone();
            // 비어 있는 칸은 Art/UI/train N.png ("N번 칸" 이미지)로 채움
            if (carNumber.carSprites == null || carNumber.carSprites.Length < 9)
                System.Array.Resize(ref carNumber.carSprites, 9);
            for (int i = 0; i < carNumber.carSprites.Length; i++)
                if (carNumber.carSprites[i] == null)
                    carNumber.carSprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{CarNumberSpriteDir}/train {i}.png");
            carNumber.currentCarNumber = 0;

            int segmentCount = sanity.sanitySegments.Length;
            PrefabUtility.SaveAsPrefabAsset(root, HudPrefabPath);
            Object.DestroyImmediate(root);

            // 2) Cabin에 배치 (이미 있으면 지우고 다시)
            var cabin = EditorSceneManager.OpenScene(CabinScene, OpenSceneMode.Single);
            var old = FindRoot(cabin, HudName);
            if (old != null) Object.DestroyImmediate(old);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, cabin);
            instance.name = HudName;

            EditorSceneManager.MarkSceneDirty(cabin);
            EditorSceneManager.SaveScene(cabin);

            Debug.Log($"[GreenPig] Cabin HUD 세팅 완료 — 정신력 칸 {segmentCount}개, {HudPrefabPath}");
        }

        static GameObject FindRoot(Scene scene, string name) =>
            scene.GetRootGameObjects().FirstOrDefault(g => g.name == name);

        static int SegmentNumber(string name) =>
            int.TryParse(name.Substring("SanitySegment".Length), out var n) ? n : int.MaxValue;
    }
}
#endif
