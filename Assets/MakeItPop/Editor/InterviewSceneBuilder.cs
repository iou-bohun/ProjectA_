using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MakeItPop.EditorTools
{
    /// <summary>
    /// 그림으로 된 인터뷰 화면과 인물, 장소 프리팹. 위치와 크기는 TempArt/layout.json의
    /// interview 항목을 따르고, 파일에 없는 세부 위치만 여기에 적는다. 좌표는 1920x1080, 왼쪽 위 기준이다.
    /// </summary>
    public static partial class PrototypeBuilder
    {
        private static readonly Vector2 ScreenSize = new Vector2(1920, 1080);

        /// <summary>MIP_Interview 씬에 그림 화면을 더한다. 이미 있으면 아무것도 바꾸지 않는다.</summary>
        [MenuItem("Make It Pop/인터뷰 씬에 그림 화면 넣기")]
        public static void AddIllustratedInterview()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Play를 멈춘 뒤 실행해 주세요."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            layout = TempArtLayout.Load();
            config = AssetDatabase.LoadAssetAtPath<GameConfig>($"{Root}/Data/GameConfig.asset");
            InterviewScreenData bakery = InterviewContent.CreateBakery();
            CommissionData first = config.commissions[0];
            if (first.interviewScreen == null)
            {
                first.interviewScreen = bakery;
                EditorUtility.SetDirty(first);
            }
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.OpenScene(ScenePath(SceneFlow.Interview));
            if (Object.FindAnyObjectByType<IllustratedInterview>(FindObjectsInactive.Include) != null) return;

            var controller = Object.FindAnyObjectByType<InterviewController>();
            GameObject buttonView = GameObject.Find("Canvas");
            Assign(controller, "buttonView", buttonView);
            Assign(controller, "illustratedView", BuildIllustratedInterview());
            buttonView.SetActive(false);
            EditorSceneManager.SaveScene(scene);
        }

        // ==================== 프리팹 ====================

        public static InterviewPersonView InterviewPersonPrefab(string id) =>
            Prefab("Interview_" + id, () => CreateInterviewPerson(id)).GetComponent<InterviewPersonView>();

        public static InterviewShop InterviewShopPrefab() =>
            Prefab("Interview_BakeryShop", CreateBakeryShop).GetComponent<InterviewShop>();

        private static GameObject CreateInterviewPerson(string id)
        {
            RectTransform root = ScreenRect("Interview_" + id, null);
            var view = root.gameObject.AddComponent<InterviewPersonView>();
            foreach (TempArtLayout.Placement p in layout.interview.placements)
            {
                if (!p.state.StartsWith("dialogue_") || !p.id.StartsWith(id + "_")) continue;
                GameObject part = Place(root, p).gameObject;
                string name = p.id.Substring(id.Length + 1);
                if (name == "arm" && id == "ovenja") view.arm = part; // 걱정할 때는 팔을 내린다
                if (!name.StartsWith("face")) continue;

                // "face"뿐이면 표정이 하나인 인물이다.
                System.Enum.TryParse(name.Replace("face", "").Trim('_'), true, out InterviewFace face);
                view.faces.Add(new InterviewPersonView.FaceView
                {
                    face = face, image = part, hideArm = id == "ovenja" && face == InterviewFace.Worried
                });
                part.SetActive(view.faces.Count == 1);
            }
            return root.gameObject;
        }

        private static GameObject CreateBakeryShop()
        {
            RectTransform root = ScreenRect("Interview_BakeryShop", null);
            var shop = root.gameObject.AddComponent<InterviewShop>();
            RectTransform owner = null;
            foreach (TempArtLayout.Placement p in layout.interview.placements)
            {
                bool isUi = p.file.Contains("ui/");
                if (p.state != "shop" || isUi) continue;
                bool isOwner = p.id.StartsWith("ovenja_");
                if (isOwner && owner == null) owner = Layer("Owner", root);
                RectTransform part = Place(isOwner ? owner : root, p);
                if (p.id == "background") part.GetComponent<Image>().raycastTarget = true; // 빈 곳을 누른 것도 받는다
                if (p.id == "oven_flame") Assign(shop, "flame", part);
                if (p.id == "baby_dragon") Assign(shop, "sleeper", part);
            }
            Assign(shop, "owner", owner.gameObject);
            Set(shop, "ownerPersonId", p => p.stringValue = "ovenja");

            RectTransform spots = Layer("Hotspots", root);
            foreach (TempArtLayout.Hotspot info in layout.interview.hotspots)
            {
                RectTransform spot = Rect(info.id, spots);
                TopLeft(spot, info.rect[0], info.rect[1], info.rect[2], info.rect[3]);
                spot.gameObject.AddComponent<Image>().color = Color.clear;

                RectTransform hint = Layer("Hint", spot);
                var fill = hint.gameObject.AddComponent<Image>();
                fill.color = new Color(1f, 0.98f, 0.94f, 0.16f);
                fill.raycastTarget = false;
                DashedFrame(hint, "popup/clue_empty_dash", 8, info.rect[3]);

                var hotspot = spot.gameObject.AddComponent<InterviewHotspot>();
                Set(hotspot, "talkId", p => p.stringValue = info.id);
                if (info.id == "owner") Set(hotspot, "repeatTalkId", p => p.stringValue = "again");
                Assign(hotspot, "hint", hint.gameObject);
                hint.gameObject.SetActive(false);
            }
            return root.gameObject;
        }

        // ==================== 씬 ====================

        private static IllustratedInterview BuildIllustratedInterview()
        {
            var view = new GameObject("IllustratedInterview").AddComponent<IllustratedInterview>();

            // 장소는 카메라가 그려야 대화할 때 흐린 배경을 만들 수 있다.
            Transform shopCanvas = InterviewCanvas("ShopCanvas", view.transform, RenderMode.ScreenSpaceCamera);
            RectTransform shopSlot = ScreenRect("ShopSlot", shopCanvas);

            Transform canvas = InterviewCanvas("TalkCanvas", view.transform, RenderMode.ScreenSpaceOverlay);
            Assign(view, "shopCamera", Camera.main);
            Assign(view, "shopSlot", shopSlot);
            Assign(view, "backdrop", BuildBackdrop(canvas));
            BuildInterviewTop(ScreenRect("Top", canvas), view);
            Assign(view, "dialogue", BuildDialogue(canvas));
            Assign(view, "cluePopup", BuildCluePopup(canvas));
            Assign(view, "notebook", BuildInterviewNotebook(canvas));
            BuildToast(canvas, view);
            Assign(view, "burst", BuildBurst(canvas));
            BuildLens(canvas);

            var sound = view.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            Assign(view, "sound", sound);
            Assign(view, "objectClip", LoadSound("click_object"));
            Assign(view, "emptyClip", LoadSound("click_empty"));
            Assign(view, "choiceClip", LoadSound("choice"));
            Assign(view, "clueClip", LoadSound("clue_found"));
            return view;
        }

        private static Transform InterviewCanvas(string name, Transform parent, RenderMode mode)
        {
            var rect = Rect(name, parent);
            var canvas = rect.gameObject.AddComponent<Canvas>();
            canvas.renderMode = mode;
            if (mode == RenderMode.ScreenSpaceCamera)
            {
                canvas.worldCamera = Camera.main;
                canvas.planeDistance = 10;
            }
            var scaler = rect.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            rect.gameObject.AddComponent<GraphicRaycaster>();
            return rect;
        }

        private static InterviewBackdrop BuildBackdrop(Transform canvas)
        {
            RectTransform rect = Layer("Backdrop", canvas);
            var backdrop = rect.gameObject.AddComponent<InterviewBackdrop>();
            Assign(backdrop, "image", rect.gameObject.AddComponent<RawImage>());
            rect.gameObject.SetActive(false);
            return backdrop;
        }

        private static void BuildInterviewTop(RectTransform top, IllustratedInterview view)
        {
            Place(top, Placement("shop", "title"));
            Assign(view, "titleText", AreaLabel(top, "TitleText", layout.interview.text_areas.title, TextAnchor.MiddleLeft));

            RectTransform buttons = Layer("Buttons", top);
            Assign(view, "topButtons", buttons.gameObject);
            Assign(view, "hintButton", PaperButton(buttons, Placement("shop", "hint_button"), 26));
            Assign(view, "soundButton", PaperButton(buttons, Placement("shop", "sound_button"), 26));
            Assign(view, "toggleOnSprite", LoadArt("ui/label_yellow"));
            Assign(view, "toggleOffSprite", LoadArt("ui/label_cream"));

            RectTransform count = Place(buttons, Placement("shop", "clue_count"));
            Assign(view, "notebookButton", MakeButton(count));
            Assign(view, "clueCountText",
                AreaLabel(buttons, "ClueCountText", layout.interview.text_areas.clue_count, TextAnchor.MiddleLeft));
        }

        private static InterviewDialogue BuildDialogue(Transform canvas)
        {
            RectTransform root = Layer("Dialogue", canvas);
            var dialogue = root.gameObject.AddComponent<InterviewDialogue>();
            Assign(dialogue, "advanceArea", ClickArea(root, "AdvanceArea", Color.clear));

            // 세로로 긴 화면에서도 인물의 잘린 아래쪽이 보이지 않도록 화면 아래에 맞춘다.
            RectTransform bottom = ScreenRect("Bottom", root);
            bottom.anchorMin = bottom.anchorMax = bottom.pivot = new Vector2(0.5f, 0f);
            bottom.anchoredPosition = Vector2.zero;

            RectTransform item = Rect("Item", bottom);
            Centered(item, new Vector2(0, 135), Vector2.zero);
            item.localRotation = Quaternion.Euler(0, 0, 1);
            RectTransform card = Rect("Card", item);
            Image cardImage = Paint(card, "interview/ui/item_card");
            cardImage.type = Image.Type.Sliced;
            RectTransform picture = Rect("Picture", item);
            Assign(dialogue, "item", item);
            Assign(dialogue, "itemCard", cardImage);
            Assign(dialogue, "itemImage", Paint(picture, "interview/scene/painting"));

            Assign(dialogue, "leftSlot", ScreenRect("LeftPerson", bottom));
            Assign(dialogue, "rightSlot", ScreenRect("RightPerson", bottom));
            Place(bottom, Placement("dialogue_ui", "dialog"));
            TempArtLayout.TextAreas areas = layout.interview.text_areas;
            Assign(dialogue, "leftName", NameTag(bottom, "name_left", areas.name_left));
            Assign(dialogue, "rightName", NameTag(bottom, "name_right", areas.name_right));

            Text speech = AreaLabel(bottom, "Speech", areas.dialog, TextAnchor.UpperLeft);
            speech.supportRichText = true;
            Assign(dialogue, "speech", speech);

            RectTransform mark = Rect("NextMark", bottom);
            Centered(mark, new Vector2(464, -471), new Vector2(34, 24));
            mark.localRotation = Quaternion.Euler(0, 0, 180);
            Image markImage = Paint(mark, "interview/fx/confetti");
            markImage.color = Hex("#e2504a");
            Assign(dialogue, "nextMark", mark.gameObject);

            var choices = new Object[3];
            for (int i = 0; i < choices.Length; i++)
            {
                TextButton choice = PaperButton(bottom, Placement("dialogue_ui", "choice_" + (i + 1)), 35, TextAnchor.MiddleLeft);
                var button = choice.GetComponent<Button>();
                button.transition = Selectable.Transition.SpriteSwap;
                Sprite selected = LoadArt("interview/ui/choice_selected");
                button.spriteState = new SpriteState { highlightedSprite = selected, pressedSprite = selected };
                choices[i] = choice;
            }
            AssignArray(dialogue, "choiceButtons", choices);
            root.gameObject.SetActive(false);
            return dialogue;
        }

        private static Text NameTag(Transform parent, string id, TempArtLayout.TextArea area)
        {
            TempArtLayout.Placement p = Placement("dialogue_ui", id);
            RectTransform tag = Place(parent, p);
            Text text = InkLabel(tag, "Text", 16, area.rect[1] - p.rect[1], p.rect[2] - 32, area.rect[3], area.size, TextAnchor.MiddleCenter);
            text.color = Cream;
            return text;
        }

        private static InterviewCluePopup BuildCluePopup(Transform canvas)
        {
            RectTransform root = Layer("CluePopup", canvas);
            var popup = root.gameObject.AddComponent<InterviewCluePopup>();
            Assign(popup, "closeArea", ClickArea(root, "CloseArea", new Color(0.23f, 0.11f, 0.19f, 0.6f)));

            RectTransform center = ScreenRect("Center", root);
            Assign(popup, "medal", Place(center, Placement("clue_found", "medal")));

            Text title = AreaLabel(center, "Title", layout.interview.text_areas.clue_found, TextAnchor.MiddleCenter);
            title.font = HeavyFont;
            title.color = Hex("#fbc93d");
            foreach (Vector2 distance in new[] { new Vector2(4, 4), new Vector2(4, 0), new Vector2(0, 4) })
            {
                var outline = title.gameObject.AddComponent<Outline>();
                outline.effectColor = Ink;
                outline.effectDistance = distance;
            }
            Localize(title, "ui.clue_found");

            RectTransform plate = Place(center, Placement("clue_found", "plate"));
            plate.localRotation = Quaternion.Euler(0, 0, 0.8f);
            Assign(popup, "clueText", InkLabel(plate, "Text", 36, 8, 728, 80, 40, TextAnchor.MiddleCenter));
            root.gameObject.SetActive(false);
            return popup;
        }

        private static InterviewNotebook BuildInterviewNotebook(Transform canvas)
        {
            RectTransform root = Layer("Notebook", canvas);
            var notebook = root.gameObject.AddComponent<InterviewNotebook>();
            Assign(notebook, "closeArea", ClickArea(root, "CloseArea", new Color(0.23f, 0.11f, 0.19f, 0.4f)));

            RectTransform page = ScreenRect("Page", root);
            Assign(notebook, "page", page);
            // 수첩 그림을 눌렀을 때는 닫히지 않게 한다.
            Place(page, Placement("notebook", "panel")).GetComponent<Image>().raycastTarget = true;

            Text title = InkLabel(page, "Title", 1332, 132, 330, 80, 44, TextAnchor.MiddleLeft);
            title.color = Cream;
            Localize(title, "ui.notebook");
            Text count = InkLabel(page, "Count", 1664, 132, 140, 80, 48, TextAnchor.MiddleRight);
            count.color = Hex("#fbc93d");
            Assign(notebook, "countText", count);

            TempArtLayout.Placement firstSlip = Placement("notebook", "slip_1");
            float x = firstSlip.rect[0], y = firstSlip.rect[1], w = firstSlip.rect[2], h = firstSlip.rect[3];
            RectTransform list = Rect("List", page);
            TopLeft(list, x, y, w, h * 5);
            var vertical = list.gameObject.AddComponent<VerticalLayoutGroup>();
            vertical.childControlHeight = vertical.childControlWidth = false;
            vertical.childForceExpandHeight = false;

            RectTransform found = Rect("FoundTemplate", list);
            TopLeft(found, 0, 0, w, h);
            Paint(found, firstSlip.file.Replace(".png", "")).type = Image.Type.Sliced;
            InkLabel(found, "Text", 46, 8, w - 76, h - 22, 30, TextAnchor.MiddleLeft);
            found.gameObject.SetActive(false);

            RectTransform unknown = Rect("UnknownTemplate", list);
            TopLeft(unknown, 0, 0, w, h);
            Picture(unknown, "Slot", 3, 10, 472, 92, "interview/ui/clue_slot_empty");
            Text empty = InkLabel(unknown, "Text", 27, 16, 420, 80, 26, TextAnchor.MiddleLeft);
            empty.color = SoftInk;
            Localize(empty, "ui.clue_unknown");
            unknown.gameObject.SetActive(false);

            Assign(notebook, "list", list);
            Assign(notebook, "foundTemplate", found.gameObject);
            Assign(notebook, "unknownTemplate", unknown.gameObject);
            var slips = new Object[5];
            for (int i = 0; i < slips.Length; i++) slips[i] = LoadArt(Placement("notebook", "slip_" + (i + 1)).file.Replace(".png", ""));
            AssignArray(notebook, "slipSprites", slips);

            TextButton start = PaperButton(page, Placement("notebook", "start_button"), 32);
            Localize(start.transform.Find("Label").GetComponent<Text>(), "ui.start_work");
            Assign(notebook, "startButton", start.GetComponent<Button>());
            TextButton close = PaperButton(page, Placement("notebook", "close_button"), 30);
            Localize(close.transform.Find("Label").GetComponent<Text>(), "ui.close");
            Assign(notebook, "closeButton", close.GetComponent<Button>());
            root.gameObject.SetActive(false);
            return notebook;
        }

        private static void BuildToast(Transform canvas, IllustratedInterview view)
        {
            RectTransform toast = Rect("Toast", canvas);
            Centered(toast, new Vector2(0, 350), new Vector2(900, 90));
            Paint(toast, "interview/ui/toast").type = Image.Type.Sliced;
            var group = toast.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Text text = InkLabel(toast, "Text", 0, 0, 0, 0, 32, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(0, 8);
            text.resizeTextForBestFit = false; // 글 길이에 맞춰 종이를 늘린다
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.color = Cream;
            Assign(view, "toast", group);
            Assign(view, "toastText", text);
            toast.gameObject.SetActive(false);
        }

        private static PaperBurst BuildBurst(Transform canvas)
        {
            var burst = Layer("PaperBurst", canvas).gameObject.AddComponent<PaperBurst>();
            Assign(burst, "sprite", LoadArt("interview/fx/confetti"));
            string[] colors = { "#e2504a", "#f58f3c", "#fbc93d", "#6fae52", "#f9a3ae", "#c39ad0" };
            Set(burst, "colors", p =>
            {
                p.arraySize = colors.Length;
                for (int i = 0; i < colors.Length; i++) p.GetArrayElementAtIndex(i).colorValue = Hex(colors[i]);
            });
            return burst;
        }

        private static void BuildLens(Transform canvas)
        {
            RectTransform cursor = Rect("LensCursor", canvas);
            Centered(cursor, Vector2.zero, Vector2.zero);
            var lens = cursor.gameObject.AddComponent<LensCursor>();
            string[] fields = { "normal", "hit" }, files = { "interview/cursor/lens", "interview/cursor/lens_hit" };
            for (int i = 0; i < fields.Length; i++)
            {
                TempArtLayout.SpriteInfo info = layout.Sprite(files[i]);
                RectTransform shape = Rect(fields[i], cursor);
                Centered(shape, Vector2.zero, new Vector2(info.size_1080p[0], info.size_1080p[1]));
                shape.pivot = new Vector2(info.pivot_normalized[0], info.pivot_normalized[1]); // 알의 가운데가 마우스 위치
                Paint(shape, files[i]);
                shape.gameObject.SetActive(false);
                Assign(lens, fields[i], shape.gameObject);
            }
        }

        // ==================== 도우미 ====================

        private static AudioClip LoadSound(string file) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>($"{Root}/Audio/{file}.wav");

        private static TempArtLayout.Placement Placement(string state, string id) =>
            layout.interview.placements.Find(p => p.state == state && p.id == id);

        /// <summary>1920x1080 크기로 가운데에 놓이는 빈 묶음.</summary>
        private static RectTransform ScreenRect(string name, Transform parent)
        {
            RectTransform rect = Rect(name, parent);
            Centered(rect, Vector2.zero, ScreenSize);
            return rect;
        }

        /// <summary>배치표의 interview.placements에 적힌 위치와 크기로 그림을 놓는다.</summary>
        private static RectTransform Place(Transform parent, TempArtLayout.Placement p)
        {
            string file = p.file.Replace(".png", "");
            RectTransform rect = Rect(p.id, parent);
            var size = new Vector2(p.rect[2], p.rect[3]);
            // rect와 anchored_from_center가 어긋나면 rect를 따른다.
            Centered(rect, new Vector2(p.rect[0] + size.x / 2 - 960, 540 - p.rect[1] - size.y / 2), size);
            MovePivot(rect, layout.Sprite(file));
            Image image = Paint(rect, file);
            if (image.hasBorder) image.type = Image.Type.Sliced;
            return rect;
        }

        private static Text AreaLabel(Transform parent, string name, TempArtLayout.TextArea area, TextAnchor anchor)
        {
            Text text = InkLabel(parent, name, area.rect[0], area.rect[1], area.rect[2], area.rect[3], area.size, anchor);
            return text;
        }

        private static Button MakeButton(RectTransform rect)
        {
            rect.GetComponent<Image>().raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        private static TextButton PaperButton(Transform parent, TempArtLayout.Placement p, int fontSize,
            TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            RectTransform rect = Place(parent, p);
            Button button = MakeButton(rect);
            Text label = InkLabel(rect, "Label", 0, 0, 0, 0, fontSize, anchor);
            Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(anchor == TextAnchor.MiddleLeft ? 36 : 12, 10);
            label.rectTransform.offsetMax = new Vector2(-14, -2);
            var textButton = rect.gameObject.AddComponent<TextButton>();
            Assign(textButton, "button", button);
            Assign(textButton, "label", label);
            return textButton;
        }

        /// <summary>화면 전체를 덮는 버튼.</summary>
        private static Button ClickArea(Transform parent, string name, Color color)
        {
            RectTransform rect = Layer(name, parent);
            rect.gameObject.AddComponent<Image>().color = color;
            Button button = MakeButton(rect);
            button.transition = Selectable.Transition.None;
            return button;
        }
    }
}
