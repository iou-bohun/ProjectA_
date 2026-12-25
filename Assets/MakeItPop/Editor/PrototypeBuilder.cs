using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MakeItPop.EditorTools
{
    /// <summary>
    /// 프로토타입의 데이터, 프리팹, 씬을 만들고 Inspector 참조까지 연결한다.
    /// 이미 있는 파일은 건너뛰므로 직접 수정한 씬이나 에셋을 덮어쓰지 않는다.
    /// 처음 상태로 되돌리고 싶은 씬이 있으면 그 씬 파일만 지운 뒤 메뉴를 다시 실행한다.
    /// </summary>
    public static class PrototypeBuilder
    {
        public const string Root = "Assets/MakeItPop";

        private static readonly Color Background = new Color(0.16f, 0.13f, 0.18f);
        private static readonly Color PanelColor = new Color(0.24f, 0.2f, 0.27f);
        private static readonly Color ButtonColor = new Color(0.93f, 0.86f, 0.72f);
        private static readonly Color AccentColor = new Color(0.95f, 0.7f, 0.3f);
        private static readonly Color PaperColor = new Color(0.9f, 0.84f, 0.72f);
        private static readonly Color TextColor = new Color(0.96f, 0.93f, 0.87f);

        private static GameConfig config;
        private static TextButton buttonPrefab;
        private static PosterItemView itemPrefab;
        private static RectTransform personPrefab;

        [MenuItem("Make It Pop/없는 데이터·프리팹·씬 만들기")]
        public static void BuildMissing()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Play를 멈춘 뒤 실행해 주세요."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            foreach (string folder in new[] { "Data", "Prefabs", "Scenes" })
                if (!AssetDatabase.IsValidFolder($"{Root}/{folder}")) AssetDatabase.CreateFolder(Root, folder);

            config = PrototypeContent.CreateAll();
            BuildPrefabs();
            AssetDatabase.SaveAssets();

            BuildScene(SceneFlow.Lobby, BuildLobby);
            BuildScene(SceneFlow.Interview, BuildInterview);
            BuildScene(SceneFlow.Workshop, BuildWorkshop);
            BuildScene(SceneFlow.Result, BuildResult);

            EditorSceneManager.OpenScene(ScenePath(SceneFlow.Lobby));
            Debug.Log("Make It Pop 프로토타입 준비 완료");
        }

        private static string ScenePath(string name) => $"{Root}/Scenes/{name}.unity";

        private static void BuildScene(string name, System.Action<Transform> build)
        {
            string path = ScenePath(name);
            if (!File.Exists(path))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
                camera.transform.position = new Vector3(0, 0, -10);
                camera.GetComponent<Camera>().orthographic = true;
                camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
                camera.GetComponent<Camera>().backgroundColor = Background;

                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

                var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasObject.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

                // 화면 비율이 달라져도 1920x1080 배치를 가운데에 유지한다.
                RectTransform layout = Rect("Layout", canvasObject.transform);
                layout.anchorMin = layout.anchorMax = layout.pivot = new Vector2(0.5f, 0.5f);
                layout.sizeDelta = new Vector2(1920, 1080);

                build(layout);
                EditorSceneManager.SaveScene(scene, path);
            }
            AddToBuildScenes(path);
        }

        /// <summary>기존 목록은 그대로 두고 뒤에 추가만 한다.</summary>
        private static void AddToBuildScenes(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path)) return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ==================== 프리팹 ====================

        private static void BuildPrefabs()
        {
            buttonPrefab = Prefab("TextButton", () => Button(null, "TextButton", 0, 0, 300, 70).gameObject).GetComponent<TextButton>();
            itemPrefab = Prefab("PosterItem", CreatePosterItem).GetComponent<PosterItemView>();
            personPrefab = Prefab("Person", CreatePerson).GetComponent<RectTransform>();
        }

        private static GameObject Prefab(string name, System.Func<GameObject> create)
        {
            string path = $"{Root}/Prefabs/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            GameObject temp = create();
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return saved;
        }

        private static GameObject CreatePosterItem()
        {
            RectTransform root = Rect("PosterItem", null);
            TopLeft(root, 0, 0, 100, 100);
            var picture = root.gameObject.AddComponent<Image>();

            Text label = Label(root, "Label", 0, 0, 0, 0, 20, TextAnchor.MiddleCenter);
            Stretch(label.rectTransform);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 1;
            label.resizeTextMaxSize = 120;
            // Truncate여야 글자 크기가 상자의 높이에도 맞춰진다.
            label.verticalOverflow = VerticalWrapMode.Truncate;

            RectTransform frame = Rect("SelectionFrame", root);
            Stretch(frame);
            FrameLine(frame, "Top", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 3));
            FrameLine(frame, "Bottom", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 3));
            FrameLine(frame, "Left", new Vector2(0, 0), new Vector2(0, 1), new Vector2(3, 0));
            FrameLine(frame, "Right", new Vector2(1, 0), new Vector2(1, 1), new Vector2(3, 0));

            RectTransform handle = Rect("ResizeHandle", frame);
            handle.anchorMin = handle.anchorMax = new Vector2(1, 0);
            handle.sizeDelta = new Vector2(24, 24);
            handle.gameObject.AddComponent<Image>().color = AccentColor;

            var view = root.gameObject.AddComponent<PosterItemView>();
            Assign(view, "picture", picture);
            Assign(view, "label", label);
            Assign(view, "selectionFrame", frame.gameObject);
            Assign(view, "resizeHandle", handle);
            return root.gameObject;
        }

        private static void FrameLine(Transform parent, string name, Vector2 min, Vector2 max, Vector2 size)
        {
            RectTransform line = Rect(name, parent);
            line.anchorMin = min;
            line.anchorMax = max;
            line.sizeDelta = size;
            var image = line.gameObject.AddComponent<Image>();
            image.color = AccentColor;
            image.raycastTarget = false;
        }

        private static GameObject CreatePerson()
        {
            RectTransform person = Rect("Person", null);
            person.sizeDelta = new Vector2(44, 44);
            var image = person.gameObject.AddComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            image.raycastTarget = false;
            return person.gameObject;
        }

        // ==================== 씬 ====================

        private static void BuildLobby(Transform root)
        {
            Label(root, "Title", 60, 40, 900, 70, 48, TextAnchor.MiddleLeft, "Make It Pop!  대기실");
            Text status = Label(root, "Status", 1160, 40, 700, 70, 36, TextAnchor.MiddleRight);

            RectTransform listPanel = Panel(root, "CommissionPanel", 60, 140, 520, 880);
            Label(listPanel, "Header", 30, 20, 460, 50, 30, TextAnchor.MiddleLeft, "의뢰 게시판");
            Transform list = List(listPanel, "CommissionList", 30, 90, 460, 760, 460, 110);

            RectTransform detailPanel = Panel(root, "DetailPanel", 620, 140, 640, 880);
            Text detail = Label(detailPanel, "Detail", 40, 40, 560, 660, 30, TextAnchor.UpperLeft);
            TextButton accept = Button(detailPanel, "AcceptButton", 40, 740, 560, 100, AccentColor);

            RectTransform upgradePanel = Panel(root, "UpgradePanel", 1300, 140, 560, 880);
            Label(upgradePanel, "Header", 30, 20, 500, 50, 30, TextAnchor.MiddleLeft, "오브젝트 강화");
            Text message = Label(upgradePanel, "Message", 30, 80, 500, 60, 22, TextAnchor.MiddleLeft);
            Transform upgrades = List(upgradePanel, "UpgradeList", 30, 160, 500, 690, 500, 120);

            var controller = Controller<LobbyController>();
            Assign(controller, "statusText", status);
            Assign(controller, "commissionList", list);
            Assign(controller, "commissionDetail", detail);
            Assign(controller, "acceptButton", accept);
            Assign(controller, "upgradeList", upgrades);
            Assign(controller, "upgradeMessage", message);
        }

        private static void BuildInterview(Transform root)
        {
            RectTransform clientPanel = Panel(root, "ClientPanel", 60, 40, 1240, 170);
            Image portrait = Panel(clientPanel, "Portrait", 25, 25, 120, 120).GetComponent<Image>();
            Text client = Label(clientPanel, "ClientText", 175, 20, 1040, 130, 32, TextAnchor.MiddleLeft);

            string[] names = { "가게 둘러보기", "클라이언트와 대화", "광장 전령의 소식", "마을의 소문" };
            var lists = new Object[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                RectTransform panel = Panel(root, $"Source_{(ClueSource)i}", 60 + i * 315, 240, 295, 460);
                Label(panel, "Header", 15, 15, 265, 45, 26, TextAnchor.MiddleCenter, names[i]);
                lists[i] = List(panel, "List", 15, 75, 265, 370, 265, 80);
            }

            RectTransform dialoguePanel = Panel(root, "DialoguePanel", 60, 730, 1240, 300);
            Text dialogue = Label(dialoguePanel, "DialogueText", 40, 30, 880, 240, 30, TextAnchor.UpperLeft);
            TextButton press = Button(dialoguePanel, "PressButton", 950, 100, 250, 100, AccentColor);

            RectTransform notebook = Panel(root, "NotebookPanel", 1340, 40, 520, 860);
            Text count = Label(notebook, "ClueCount", 30, 20, 460, 60, 34, TextAnchor.MiddleLeft);
            Text notes = Label(notebook, "Notes", 30, 100, 460, 730, 26, TextAnchor.UpperLeft);
            TextButton start = Button(root, "StartWorkButton", 1340, 930, 520, 100, AccentColor);

            var controller = Controller<InterviewController>();
            Assign(controller, "clientText", client);
            Assign(controller, "clientPortrait", portrait);
            AssignArray(controller, "sourceLists", lists);
            Assign(controller, "dialogueText", dialogue);
            Assign(controller, "pressButton", press);
            Assign(controller, "clueCountText", count);
            Assign(controller, "notebookText", notes);
            Assign(controller, "startWorkButton", start);
        }

        private static void BuildWorkshop(Transform root)
        {
            // 왼쪽: 도구
            RectTransform tools = Panel(root, "ToolPanel", 40, 40, 580, 1000);
            Label(tools, "PictureHeader", 25, 15, 530, 40, 24, TextAnchor.MiddleLeft, "그림");
            Transform pictures = List(tools, "PictureList", 25, 60, 530, 60, 170, 56);
            Label(tools, "PhraseHeader", 25, 135, 530, 40, 24, TextAnchor.MiddleLeft, "문구");
            Transform phrases = List(tools, "PhraseList", 25, 180, 530, 130, 260, 56);
            Label(tools, "ColorHeader", 25, 325, 530, 40, 24, TextAnchor.MiddleLeft, "색");
            Transform colors = List(tools, "ColorList", 25, 370, 530, 130, 98, 56);
            Label(tools, "FontHeader", 25, 515, 530, 40, 24, TextAnchor.MiddleLeft, "글씨체 (문구에만 적용)");
            Transform fonts = List(tools, "FontList", 25, 560, 530, 60, 170, 56);
            Text selection = Label(tools, "SelectionText", 25, 650, 530, 90, 26, TextAnchor.MiddleLeft);
            TextButton delete = Button(tools, "DeleteButton", 25, 750, 530, 64);
            Label(tools, "Help", 25, 835, 530, 150, 21, TextAnchor.UpperLeft,
                "끌어서 이동, 노란 손잡이를 끌어 크기 조절\n방향키: 한 칸 이동\nShift + 방향키: 크기 조절\nDelete: 지우기");

            // 가운데: 벽보 (한 칸 34픽셀)
            PosterView poster = Poster(root, 660, 74, 680, 952);

            // 오른쪽: 의뢰와 제출
            RectTransform info = Panel(root, "InfoPanel", 1380, 40, 500, 1000);
            Text timerText = Label(info, "TimerText", 25, 15, 450, 60, 38, TextAnchor.MiddleCenter);
            Text request = Label(info, "RequestText", 25, 80, 450, 80, 24, TextAnchor.MiddleLeft);
            Image portrait = Panel(info, "Portrait", 25, 170, 130, 130).GetComponent<Image>();
            Text face = Label(portrait.transform, "Face", 0, 0, 130, 130, 34, TextAnchor.MiddleCenter);
            Text speech = Label(info, "SpeechText", 175, 170, 300, 130, 25, TextAnchor.MiddleLeft);
            Label(info, "NotebookHeader", 25, 315, 450, 40, 24, TextAnchor.MiddleLeft, "단서 수첩");
            Text notes = Label(info, "Notes", 25, 360, 450, 330, 22, TextAnchor.UpperLeft);
            Text checkResult = Label(info, "CheckText", 25, 700, 450, 50, 28, TextAnchor.MiddleCenter);
            TextButton check = Button(info, "CheckButton", 25, 760, 450, 90);
            TextButton submit = Button(info, "SubmitButton", 25, 870, 450, 100, AccentColor);

            var controller = Controller<WorkshopController>();
            var timer = controller.gameObject.AddComponent<DeadlineTimer>();
            Assign(timer, "timerText", timerText);
            var reaction = controller.gameObject.AddComponent<ClientReaction>();
            Assign(reaction, "portrait", portrait);
            Assign(reaction, "faceText", face);
            Assign(reaction, "speechText", speech);

            Assign(controller, "poster", poster);
            Assign(controller, "timer", timer);
            Assign(controller, "reaction", reaction);
            Assign(controller, "pictureList", pictures);
            Assign(controller, "phraseList", phrases);
            Assign(controller, "colorList", colors);
            Assign(controller, "fontList", fonts);
            Assign(controller, "selectionText", selection);
            Assign(controller, "deleteButton", delete);
            Assign(controller, "requestText", request);
            Assign(controller, "notebookText", notes);
            Assign(controller, "checkButton", check);
            Assign(controller, "checkText", checkResult);
            Assign(controller, "submitButton", submit);
        }

        private static void BuildResult(Transform root)
        {
            Text title = Label(root, "Title", 60, 30, 1000, 70, 38, TextAnchor.MiddleLeft);

            Panel(root, "NoticeBoard", 60, 120, 900, 780).GetComponent<Image>().color = new Color(0.42f, 0.29f, 0.19f);
            PosterView poster = Poster(root, 270, 150, 480, 672);
            RectTransform crowd = Rect("CrowdLayer", root);
            TopLeft(crowd, 90, 870, 840, 150);

            RectTransform panel = Panel(root, "ScorePanel", 1000, 120, 860, 780);
            Text performance = Label(panel, "Performance", 40, 30, 780, 130, 28, TextAnchor.MiddleLeft);
            Text score = Label(panel, "Score", 40, 180, 780, 570, 26, TextAnchor.UpperLeft);

            TextButton skip = Button(root, "SkipButton", 1000, 930, 860, 100);
            TextButton retry = Button(root, "RetryButton", 1000, 930, 415, 100);
            TextButton lobby = Button(root, "LobbyButton", 1445, 930, 415, 100, AccentColor);

            var controller = Controller<ResultController>(false);
            Assign(controller, "poster", poster);
            Assign(controller, "crowdLayer", crowd);
            Assign(controller, "personPrefab", personPrefab);
            Assign(controller, "titleText", title);
            Assign(controller, "performanceText", performance);
            Assign(controller, "scoreText", score);
            Assign(controller, "skipButton", skip);
            Assign(controller, "retryButton", retry);
            Assign(controller, "lobbyButton", lobby);
        }

        // ==================== 공용 도우미 ====================

        private static PosterView Poster(Transform root, float x, float y, float w, float h)
        {
            RectTransform paper = Panel(root, "Poster", x, y, w, h);
            paper.GetComponent<Image>().color = PaperColor;
            RectTransform grid = Rect("GridLayer", paper);
            Stretch(grid);
            RectTransform items = Rect("ItemLayer", paper);
            Stretch(items);
            var view = paper.gameObject.AddComponent<PosterView>();
            Assign(view, "itemPrefab", itemPrefab);
            Assign(view, "paper", paper);
            Assign(view, "gridLayer", grid);
            Assign(view, "itemLayer", items);
            return view;
        }

        private static T Controller<T>(bool usesButtonPrefab = true) where T : MonoBehaviour
        {
            var controller = new GameObject(typeof(T).Name).AddComponent<T>();
            Assign(controller, "config", config);
            if (usesButtonPrefab) Assign(controller, "buttonPrefab", buttonPrefab);
            return controller;
        }

        /// <summary>Inspector의 칸에 참조를 넣는 것과 같다.</summary>
        private static void Assign(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null) { Debug.LogError($"{target.GetType().Name}에 {field} 칸이 없습니다."); return; }
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignArray(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = LayerMask.NameToLayer("UI");
            rect.SetParent(parent, false);
            return rect;
        }

        private static void TopLeft(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static RectTransform Panel(Transform parent, string name, float x, float y, float w, float h)
        {
            RectTransform rect = Rect(name, parent);
            TopLeft(rect, x, y, w, h);
            rect.gameObject.AddComponent<Image>().color = PanelColor;
            return rect;
        }

        private static Text Label(Transform parent, string name, float x, float y, float w, float h,
            int size, TextAnchor anchor, string content = "")
        {
            RectTransform rect = Rect(name, parent);
            TopLeft(rect, x, y, w, h);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = anchor;
            text.color = TextColor;
            text.raycastTarget = false;
            text.text = content;
            return text;
        }

        private static TextButton Button(Transform parent, string name, float x, float y, float w, float h, Color? color = null)
        {
            RectTransform rect = Panel(parent, name, x, y, w, h);
            rect.GetComponent<Image>().color = color ?? ButtonColor;
            var button = rect.gameObject.AddComponent<Button>();
            // 방향키는 작업대에서 이동에 쓰므로 버튼 사이의 키보드 이동은 끈다.
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            Text label = Label(rect, "Label", 0, 0, 0, 0, 24, TextAnchor.MiddleCenter);
            Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(8, 4);
            label.rectTransform.offsetMax = new Vector2(-8, -4);
            label.color = new Color(0.17f, 0.13f, 0.1f);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 12;
            label.resizeTextMaxSize = 24;

            var textButton = rect.gameObject.AddComponent<TextButton>();
            Assign(textButton, "button", button);
            Assign(textButton, "label", label);
            return textButton;
        }

        /// <summary>버튼을 넣으면 정해진 크기로 자동 정렬되는 목록.</summary>
        private static Transform List(Transform parent, string name, float x, float y, float w, float h, float cellW, float cellH)
        {
            RectTransform rect = Rect(name, parent);
            TopLeft(rect, x, y, w, h);
            var grid = rect.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(cellW, cellH);
            grid.spacing = new Vector2(10, 10);
            return rect;
        }
    }
}
