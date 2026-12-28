using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MakeItPop.EditorTools
{
    /// <summary>
    /// 작업대 씬과 작업대 전용 프리팹. 위치와 크기는 아트에서 받은 TempArt/layout.json을 따르고,
    /// 파일에 없는 세부 위치(팝업 안의 글자 등)만 여기에 적는다. 좌표는 1920x1080, 왼쪽 위 기준이다.
    /// </summary>
    public static partial class PrototypeBuilder
    {
        private static readonly Color Ink = new Color(0.23f, 0.17f, 0.23f);
        private static readonly Color SoftInk = new Color(0.55f, 0.44f, 0.36f);
        private static readonly Color Cream = new Color(1f, 0.98f, 0.94f);

        private static TempArtLayout layout;
        private static ToolOption picturePrefab, phrasePrefab, colorPrefab, fontPrefab;
        private static LayerRow layerRowPrefab;

        private static Font SansFont => LoadFont("NotoSansKR-Regular.otf");
        private static Font SerifFont => LoadFont("NotoSerifKR-Bold.otf");
        private static Font HeavyFont => LoadFont("BlackHanSans-Regular.ttf");

        public static Font LoadFont(string file) =>
            AssetDatabase.LoadAssetAtPath<Font>(TempArtImporter.Folder + "Fonts/" + file);

        public static Sprite LoadArt(string file) =>
            AssetDatabase.LoadAssetAtPath<Sprite>(TempArtImporter.Folder + file + ".png");

        /// <summary>굵은 글꼴에 없는 글자는 NotoSansKR-Black으로 보이게 한다.</summary>
        private static void SetUpFontFallback()
        {
            string path = TempArtImporter.Folder + "Fonts/BlackHanSans-Regular.ttf";
            var importer = (TrueTypeFontImporter)AssetImporter.GetAtPath(path);
            Font fallback = LoadFont("NotoSansKR-Black.otf");
            if (importer.fontReferences.Length == 1 && importer.fontReferences[0] == fallback) return;
            importer.fontReferences = new[] { fallback };
            importer.SaveAndReimport();
        }

        // ==================== 씬 ====================

        private static void BuildWorkshop(Transform root)
        {
            layout = TempArtLayout.Load();
            Camera.main.backgroundColor = new Color(0.42f, 0.27f, 0.17f); // 배경 그림보다 넓은 화면의 여백

            // ---------- 책상 ----------
            RectTransform desk = Layer("Desk", root);
            foreach (string file in new[]
                     {
                         "desk/wood_background", "desk/mat", "deco/pencil_red", "deco/pencil_purple", "deco/scissors",
                         "deco/scrap_orange", "deco/scrap_green", "deco/scrap_pink", "deco/scrap_yellow"
                     })
                Art(desk, file);
            BuildMemo(desk);

            // ---------- 벽보 ----------
            Art(root, "poster/poster_frame");
            Art(root, "poster/poster_sheet");
            PosterView poster = Poster(root, 620, 64, 680, 952);
            poster.GetComponent<Image>().color = Color.clear; // 종이는 위의 그림이고, 이것은 클릭만 받는다
            Art(poster.transform.Find("GridLayer"), "poster/poster_grid");

            var controller = Controller<WorkshopController>(false);
            Assign(controller, "poster", poster);
            Assign(controller, "timer", BuildClock(root, controller.gameObject));
            Assign(controller, "reaction", BuildClient(root, controller.gameObject));
            BuildCheckAndSubmit(root, controller);

            // ---------- 도구와 팝업 ----------
            RectTransform tools = Layer("Tools", root);
            var group = tools.gameObject.AddComponent<PopupGroup>();

            Transform panel = Tool(group, "picture", "tools/pictures_pile", "ui.pictures", out _);
            Assign(controller, "pictureList", Grid(panel, 31, 42, 3, 122, 160, -5, 0));
            Assign(controller, "picturePrefab", picturePrefab);

            panel = Tool(group, "phrase", "tools/phrases_pile", "ui.phrases", out HoverPopup phrasePopup);
            Assign(controller, "phraseList", Grid(panel, 39, 40, 1, 344, 72, 0, -4));
            Assign(controller, "phrasePrefab", phrasePrefab);
            Assign(controller, "phrasePopup", phrasePopup);

            panel = Tool(group, "color", "tools/paint_pile", "ui.colors", out HoverPopup colorPopup);
            Assign(controller, "colorList", Grid(panel, 38, 44, 5, 69, 134, 0, 0));
            Assign(controller, "colorPrefab", colorPrefab);

            panel = Tool(group, "lettering", "tools/stamp", "ui.lettering", out HoverPopup fontPopup);
            Assign(controller, "fontList", Grid(panel, 31, 30, 3, 130, 170, -13, 0));
            Assign(controller, "fontPrefab", fontPrefab);
            Text stampGlyph = InkLabel(fontPopup.transform.Find("tools_stamp"), "Glyph", 28, 30, 76, 80, 56, TextAnchor.MiddleCenter);
            stampGlyph.rectTransform.localRotation = Quaternion.Euler(0, 0, -4);
            Assign(controller, "fontToolGlyph", stampGlyph);

            panel = Tool(group, "layer", "tools/layers_pile", "ui.layers", out HoverPopup layerPopup);
            LayerPanel layers = BuildLayerPanel(panel, layerPopup);
            Assign(controller, "layerPanel", layers);

            panel = Tool(group, "notebook", "tools/notebook", "ui.notebook_count", out HoverPopup notebookPopup);
            Assign(controller, "notebookPanel", BuildNotebookPanel(panel, notebookPopup));

            ToolCursor cursor = BuildCursor(root, colorPopup);
            Assign(layers, "cursor", cursor);
            Assign(controller, "cursor", cursor);
        }

        private static void BuildMemo(Transform parent)
        {
            RectTransform memo = Rect("ControlsMemo", parent);
            TopLeft(memo, 322, 916, 236, 200);
            memo.localRotation = Quaternion.Euler(0, 0, 2.5f);
            Stretch(Sliced(memo, "Body", "tools/memo_body"));
            Picture(memo, "Tape", 74, -14, 92, 40, "tools/memo_tape");
            Localize(InkLabel(memo, "Title", 26, 16, 180, 40, 28, TextAnchor.MiddleLeft), "ui.controls");
            string[] keys = { "ui.controls_move", "ui.controls_resize", "ui.controls_delete" };
            for (int i = 0; i < keys.Length; i++)
                Localize(InkLabel(memo, keys[i], 26, 56 + i * 32, 200, 34, 23, TextAnchor.MiddleLeft), keys[i]);
        }

        private static DeadlineTimer BuildClock(Transform root, GameObject controller)
        {
            RectTransform clock = Layer("Clock", root);
            Art(clock, "hud/clock");
            Image pie = Art(clock, "hud/clock_pie").GetComponent<Image>();
            pie.type = Image.Type.Filled;
            pie.fillMethod = Image.FillMethod.Radial360;
            pie.fillOrigin = (int)Image.Origin360.Top;
            Art(clock, "hud/clock_hand").name = "TwelveHand";
            RectTransform hand = Art(clock, "hud/clock_hand");

            Text title = InkLabel(clock, "Title", 258, 26, 155, 42, 28, TextAnchor.MiddleLeft);
            title.color = new Color(0.96f, 0.87f, 0.72f);
            Localize(title, "ui.deadline");
            Text time = InkLabel(clock, "Time", 256, 72, 166, 64, 60, TextAnchor.MiddleLeft);
            time.font = HeavyFont;

            var timer = controller.AddComponent<DeadlineTimer>();
            Assign(timer, "timerText", time);
            Assign(timer, "pie", pie);
            Assign(timer, "hand", hand);
            Set(timer, "normalColor", p => p.colorValue = new Color(0.984f, 0.788f, 0.239f));
            return timer;
        }

        private static ClientReaction BuildClient(Transform root, GameObject controller)
        {
            RectTransform client = Layer("Client", root);
            Art(client, "client/frame");
            RectTransform backdrop = Art(client, "client/backdrop");

            RectTransform placeholder = Rect("Placeholder", client);
            Centered(placeholder, backdrop.anchoredPosition, new Vector2(170, 170));
            Image placeholderImage = placeholder.gameObject.AddComponent<Image>();
            placeholderImage.raycastTarget = false;
            Text placeholderFace = Label(placeholder, "Face", 0, 0, 170, 170, 48, TextAnchor.MiddleCenter);

            RectTransform body = Art(client, "client/ovenja_body");
            RectTransform face = Art(client, "client/ovenja_face_neutral");
            PaperLabel name = PaperLabelAt(client, "q1.client", 260, Cream);

            RectTransform bubble = Rect("Bubble", client);
            TopLeft(bubble, 1346, 96, 200, 120);
            Picture(bubble, "Tail", 193, 50, 42, 36, "client/bubble_tail");
            Expand(Sliced(bubble, "Body", "client/bubble_body"), 6, 5, 10, 14);
            Text speech = InkLabel(bubble, "Speech", 12, 8, 176, 104, 30, TextAnchor.MiddleCenter);

            var reaction = controller.AddComponent<ClientReaction>();
            Assign(reaction, "nameLabel", name);
            Assign(reaction, "speechText", speech);
            Assign(reaction, "body", body.GetComponent<Image>());
            Assign(reaction, "face", face.GetComponent<Image>());
            Assign(reaction, "placeholder", placeholderImage);
            Assign(reaction, "placeholderFace", placeholderFace);
            return reaction;
        }

        private static void BuildCheckAndSubmit(Transform root, WorkshopController controller)
        {
            RectTransform check = Layer("Check", root);
            Assign(controller, "checkButton", ArtButton(check, "tools/check_magnifier"));
            Localize(PaperLabelAt(check, "ui.check", 190, Ink), "ui.check");
            Assign(controller, "checkCostLabel", PaperLabelAt(check, "ui.check_free", 190, Ink));
            Assign(controller, "checkResultLabel", PaperLabel(check, "CheckResult", true, 1690, 810, 1, 260, "ui/label_cream", Ink));
            Assign(controller, "checkRewardLabel", PaperLabel(check, "CheckReward", true, 1690, 756, -1, 260, "ui/label_yellow", Ink));

            RectTransform submit = Layer("Submit", root);
            Assign(controller, "submitButton", ArtButton(submit, "tools/submit_seal"));
            Text text = InkLabel(submit, "Label", 1730, 880, 140, 84, 60, TextAnchor.MiddleCenter);
            text.font = HeavyFont;
            text.color = Cream;
            text.rectTransform.localRotation = Quaternion.Euler(0, 0, -4);
            Assign(controller, "submitText", text);
        }

        private static LayerPanel BuildLayerPanel(Transform panel, HoverPopup popup)
        {
            RectTransform viewport = Rect("Viewport", panel);
            TopLeft(viewport, 26, 36, 354, 410);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Rect("Content", viewport);
            TopLeft(content, 0, 0, 354, 0);
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30;

            RectTransform line = Picture(content, "InsertLine", 0, 0, 350, 10, "popup/insert_line");
            line.pivot = new Vector2(0, 0.5f);

            Text hint = InkLabel(panel, "Hint", 34, 446, 334, 40, 22, TextAnchor.MiddleCenter);
            hint.color = SoftInk;
            Localize(hint, "ui.layer_hint");

            var layers = panel.gameObject.AddComponent<LayerPanel>();
            Assign(layers, "popup", popup);
            Assign(layers, "rowPrefab", layerRowPrefab);
            Assign(layers, "content", content);
            Assign(layers, "insertLine", line);
            return layers;
        }

        private static NotebookPanel BuildNotebookPanel(Transform panel, HoverPopup popup)
        {
            for (int i = 0; i < 5; i++) Picture(panel, "Ring", -16, 64 + i * 69, 44, 22, "popup/notebook_ring");

            RectTransform list = Rect("List", panel);
            TopLeft(list, 36, 32, 334, 384);
            var vertical = list.gameObject.AddComponent<VerticalLayoutGroup>();
            vertical.childControlHeight = vertical.childControlWidth = false;
            vertical.childForceExpandHeight = false;

            RectTransform found = Rect("FoundTemplate", list);
            TopLeft(found, 0, 0, 334, 60);
            Picture(found, "Dot", 0, 16, 28, 28, "popup/clue_dot");
            InkLabel(found, "Text", 38, 2, 294, 54, 23, TextAnchor.MiddleLeft);
            Solid(found, "Divider", 0, 57, 330, 2, new Color(0.78f, 0.66f, 0.47f));
            found.gameObject.SetActive(false);

            RectTransform unknown = Rect("UnknownTemplate", list);
            TopLeft(unknown, 0, 0, 334, 54);
            RectTransform frame = Rect("Frame", unknown);
            TopLeft(frame, 2, 6, 328, 42);
            DashedFrame(frame, "popup/clue_empty_dash", 6, 42);
            Text text = InkLabel(unknown, "Text", 12, 8, 308, 38, 22, TextAnchor.MiddleCenter);
            text.color = SoftInk;
            Localize(text, "ui.clue_unknown");
            unknown.gameObject.SetActive(false);

            var notebook = panel.gameObject.AddComponent<NotebookPanel>();
            Assign(notebook, "countLabel", popup.GetComponentInChildren<PaperLabel>());
            Assign(notebook, "list", list);
            Assign(notebook, "foundTemplate", found.gameObject);
            Assign(notebook, "unknownTemplate", unknown.gameObject);
            Color[] dots = { Hex("#fbc93d"), Hex("#f58f3c"), Hex("#6fae52"), Hex("#4a80b8"), Hex("#7d4f8c"), Hex("#e2504a") };
            Set(notebook, "dotColors", p =>
            {
                p.arraySize = dots.Length;
                for (int i = 0; i < dots.Length; i++) p.GetArrayElementAtIndex(i).colorValue = dots[i];
            });
            return notebook;
        }

        private static ToolCursor BuildCursor(Transform root, HoverPopup colorPopup)
        {
            RectTransform cursor = Rect("ToolCursor", root);
            Centered(cursor, Vector2.zero, Vector2.zero);

            // 붓끝과 손끝이 실제 마우스 위치에 오도록 그림을 옮겨 둔다.
            RectTransform brush = CursorShape(cursor, "Brush", new Vector2(840, 414), 0.75f,
                "cursor/brush_handle", "cursor/brush_tip_tint", "cursor/brush_tip_detail");
            RectTransform hand = CursorShape(cursor, "Hand", new Vector2(1636, 708), 0.75f, "cursor/hand_grab");

            var tool = cursor.gameObject.AddComponent<ToolCursor>();
            Assign(tool, "colorPopup", colorPopup);
            Assign(tool, "brush", brush.gameObject);
            Assign(tool, "brushTip", brush.Find("cursor_brush_tip_tint").GetComponent<Image>());
            Assign(tool, "hand", hand.gameObject);
            return tool;
        }

        private static RectTransform CursorShape(Transform parent, string name, Vector2 tip, float scale, params string[] files)
        {
            RectTransform shape = Rect(name, parent);
            Centered(shape, Vector2.zero, Vector2.zero);
            shape.localScale = Vector3.one * scale;
            var tipFromCenter = new Vector2(tip.x - 960, 540 - tip.y);
            foreach (string file in files) Art(shape, file).anchoredPosition -= tipFromCenter;
            shape.gameObject.SetActive(false);
            return shape;
        }

        // ==================== 도구 하나 (더미, 이름표, 팝업 판) ====================

        private static Transform Tool(PopupGroup group, string id, string pileFile, string labelKey, out HoverPopup popup)
        {
            RectTransform root = Layer("Tool_" + id, group.transform);
            RectTransform pile = Art(root, pileFile);
            pile.GetComponent<Image>().raycastTarget = true;

            bool isNotebook = id == "notebook";
            PaperLabel label = PaperLabelAt(root, labelKey, isNotebook ? 300 : 260, isNotebook ? Cream : Ink);
            label.GetComponent<Image>().raycastTarget = true;
            if (!isNotebook) Localize(label, labelKey); // 수첩은 개수가 들어가서 NotebookPanel이 채운다

            TempArtLayout.PopupInfo info = layout.popups.Find(p => p.id == id);
            float x = info.rect[0], y = info.rect[1], w = info.rect[2], h = info.rect[3];
            bool notchLeft = info.notch_side == "left";

            RectTransform panel = Rect("Panel", root);
            TopLeft(panel, x, y, w, h);
            // 도구 쪽 가장자리를 기준으로 커지며 열린다.
            panel.pivot = new Vector2(notchLeft ? 0 : 1, 1);
            panel.anchoredPosition = new Vector2(notchLeft ? x : x + w, -y);

            Picture(panel, "Notch", notchLeft ? -38 : w - 4, info.notch_y - y - 35, 46, 70,
                notchLeft ? "popup/panel_notch_left" : "popup/panel_notch_right").GetComponent<Image>().raycastTarget = true;
            RectTransform body = Sliced(panel, "Body", "popup/panel_body");
            Expand(body, 7, 5, 13, 17);
            body.GetComponent<Image>().raycastTarget = true;

            RectTransform fold = Rect("Fold", panel);
            fold.anchorMin = new Vector2(0, 0);
            fold.anchorMax = new Vector2(0, 1);
            fold.anchoredPosition = new Vector2(notchLeft ? 26 : w - 27, 0);
            fold.sizeDelta = new Vector2(6, -36);
            Paint(fold, "popup/panel_fold_dash").type = Image.Type.Tiled;

            PaperLabel title = PaperLabel(panel, "Title", false, 30, -26, -2, 330, "ui/label_red", Cream);
            Localize(title, info.title_key);

            popup = root.gameObject.AddComponent<HoverPopup>();
            Assign(popup, "group", group);
            Assign(popup, "pile", pile);
            Assign(popup, "panel", panel);
            Assign(popup, "labelImage", label.GetComponent<Image>());
            Assign(popup, "labelText", label.GetComponentInChildren<Text>());
            Assign(popup, "openLabelSprite", LoadArt("ui/label_yellow"));
            Set(popup, "openLabelColor", p => p.colorValue = Ink);
            if (!notchLeft) Set(popup, "pileOffset", p => p.vector2Value = new Vector2(-14, 0));
            return panel;
        }

        // ==================== 프리팹 ====================

        private static void BuildWorkshopPrefabs()
        {
            picturePrefab = Prefab("PictureCard", CreatePictureCard).GetComponent<ToolOption>();
            phrasePrefab = Prefab("PhraseRow", CreatePhraseRow).GetComponent<ToolOption>();
            colorPrefab = Prefab("ColorPot", CreateColorPot).GetComponent<ToolOption>();
            fontPrefab = Prefab("FontBlock", CreateFontBlock).GetComponent<ToolOption>();
            layerRowPrefab = Prefab("LayerRow", CreateLayerRow).GetComponent<LayerRow>();
        }

        private static GameObject CreatePictureCard()
        {
            RectTransform root = OptionRoot("PictureCard", 122, 160, "popup/picture_card", "popup/picture_card_selected", out ToolOption option);
            Assign(option, "thumbnail", Thumbnail(root, 17, 18, 84, 74, 0));
            Text label = InkLabel(root, "Label", 10, 100, 98, 44, 22, TextAnchor.MiddleCenter);
            Assign(option, "label", label);
            Assign(option, "usedBadge", Badge(root, 22, -12));
            return root.gameObject;
        }

        private static GameObject CreatePhraseRow()
        {
            RectTransform root = OptionRoot("PhraseRow", 344, 72, "popup/row", "popup/row_selected", out ToolOption option);
            Assign(option, "label", InkLabel(root, "Label", 20, 10, 214, 46, 26, TextAnchor.MiddleLeft));
            Assign(option, "usedBadge", Badge(root, 236, 11));
            return root.gameObject;
        }

        private static GameObject CreateColorPot()
        {
            RectTransform root = Rect("ColorPot", null);
            root.sizeDelta = new Vector2(69, 134);
            RectTransform ring = Picture(root, "Ring", -11.5f, -5, 86, 86, "popup/color_ring");
            RectTransform pot = Rect("Pot", root);
            pot.anchorMin = pot.anchorMax = new Vector2(0, 1);
            pot.sizeDelta = new Vector2(88, 88);
            pot.anchoredPosition = new Vector2(34.5f, -44);
            Image image = Paint(pot, "popup/pot_red");
            image.raycastTarget = true;
            Text label = InkLabel(root, "Label", 0, 74, 69, 34, 22, TextAnchor.MiddleCenter);

            ToolOption option = Option(root, image);
            Assign(option, "label", label);
            Assign(option, "highlightRing", ring.gameObject);
            return root.gameObject;
        }

        private static GameObject CreateFontBlock()
        {
            RectTransform root = Rect("FontBlock", null);
            root.sizeDelta = new Vector2(130, 170);
            Image block = Picture(root, "Block", 0, 0, 130, 144, "popup/font_block").GetComponent<Image>();
            block.raycastTarget = true;
            Text label = InkLabel(root, "Label", 10, 130, 104, 34, 22, TextAnchor.MiddleCenter);

            ToolOption option = Option(root, block);
            Assign(option, "label", label);
            Assign(option, "highlightSprite", LoadArt("popup/font_block_selected"));
            Assign(option, "thumbnail", Thumbnail(root, 18, 14, 88, 88, 64));
            return root.gameObject;
        }

        private static GameObject CreateLayerRow()
        {
            RectTransform root = Rect("LayerRow", null);
            TopLeft(root, 0, 0, 344, 72);
            Image background = Paint(root, "popup/row");
            background.type = Image.Type.Sliced;
            background.raycastTarget = true;
            Picture(root, "ThumbnailPaper", 5, 4, 62, 60, "popup/layer_thumb_bg");
            ItemThumbnail thumbnail = Thumbnail(root, 11, 9, 46, 46, 40);
            Text label = InkLabel(root, "Label", 74, 10, 208, 46, 26, TextAnchor.MiddleLeft);
            Picture(root, "Grip", 287, 22, 32, 24, "popup/drag_grip");

            var row = root.gameObject.AddComponent<LayerRow>();
            Assign(row, "background", background);
            Assign(row, "selectedSprite", LoadArt("popup/row_selected"));
            Assign(row, "label", label);
            Assign(row, "thumbnail", thumbnail);
            return root.gameObject;
        }

        private static GameObject CreatePosterItem()
        {
            RectTransform root = Rect("PosterItem", null);
            TopLeft(root, 0, 0, 100, 100);
            var picture = root.gameObject.AddComponent<Image>();

            RectTransform detail = Rect("Detail", root);
            Stretch(detail);
            var detailImage = detail.gameObject.AddComponent<Image>();
            detailImage.raycastTarget = false;

            Text label = Label(root, "Label", 0, 0, 0, 0, 20, TextAnchor.MiddleCenter);
            Stretch(label.rectTransform);
            BestFit(label, 1, 160);
            // Truncate여야 글자 크기가 상자의 높이에도 맞춰진다.
            label.verticalOverflow = VerticalWrapMode.Truncate;
            // 종이를 오려 붙인 것처럼 글자 둘레에 밝은 테두리를 두른다.
            var outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = Hex("#fffaf0");
            outline.effectDistance = new Vector2(3, -3);
            outline.useGraphicAlpha = false;

            RectTransform frame = Rect("SelectionFrame", root);
            Stretch(frame);
            RectTransform[] vertical = DashedFrame(frame, "poster/select_dash", 8, 100);

            // 다른 항목에 가려진 항목도 손잡이를 잡을 수 있도록 선택 표시만 맨 앞에 그린다.
            var frameCanvas = frame.gameObject.AddComponent<Canvas>();
            Set(frameCanvas, "m_OverrideSorting", p => p.boolValue = true);
            Set(frameCanvas, "m_SortingOrder", p => p.intValue = 1);
            frame.gameObject.AddComponent<GraphicRaycaster>();

            Vector2[] corners = { new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(1, 0) };
            var handles = new Object[corners.Length];
            for (int i = 0; i < corners.Length; i++)
            {
                RectTransform handle = Rect("ResizeHandle" + i, frame);
                handle.anchorMin = handle.anchorMax = corners[i];
                handle.sizeDelta = new Vector2(30, 30);
                Paint(handle, "poster/select_handle").raycastTarget = true;
                handles[i] = handle;
            }

            var view = root.gameObject.AddComponent<PosterItemView>();
            Assign(view, "picture", picture);
            Assign(view, "detail", detailImage);
            Assign(view, "label", label);
            Assign(view, "labelOutline", outline);
            Assign(view, "selectionFrame", frame.gameObject);
            AssignArray(view, "verticalLines", vertical);
            AssignArray(view, "resizeHandles", handles);
            return root.gameObject;
        }

        // ---------- 프리팹 도우미 ----------

        private static RectTransform OptionRoot(string name, float w, float h, string file, string highlight, out ToolOption option)
        {
            RectTransform root = Rect(name, null);
            root.sizeDelta = new Vector2(w, h);
            Image background = Paint(root, file);
            background.raycastTarget = true;
            if (background.hasBorder) background.type = Image.Type.Sliced;
            option = Option(root, background);
            Assign(option, "highlightSprite", LoadArt(highlight));
            return root;
        }

        private static ToolOption Option(RectTransform root, Image background)
        {
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var option = root.gameObject.AddComponent<ToolOption>();
            Assign(option, "button", button);
            Assign(option, "background", background);
            return option;
        }

        private static ItemThumbnail Thumbnail(Transform parent, float x, float y, float w, float h, int glyphSize)
        {
            RectTransform root = Rect("Thumbnail", parent);
            TopLeft(root, x, y, w, h);
            var thumbnail = root.gameObject.AddComponent<ItemThumbnail>();
            string[] fields = { "tintImage", "detailImage" };
            foreach (string field in fields)
            {
                RectTransform rect = Rect(field, root);
                Stretch(rect);
                var image = rect.gameObject.AddComponent<Image>();
                image.preserveAspect = true;
                image.raycastTarget = false;
                Assign(thumbnail, field, image);
            }
            if (glyphSize == 0) return thumbnail;
            Assign(thumbnail, "glyph", InkLabel(root, "Glyph", 0, 0, w, h, glyphSize, TextAnchor.MiddleCenter));
            return thumbnail;
        }

        private static GameObject Badge(Transform parent, float x, float y)
        {
            RectTransform badge = Rect("UsedBadge", parent);
            TopLeft(badge, x, y, 94, 44);
            Paint(badge, "popup/badge_used").type = Image.Type.Sliced;
            Text text = InkLabel(badge, "Text", 6, 2, 78, 34, 20, TextAnchor.MiddleCenter);
            text.color = Cream;
            Localize(text, "ui.placed");
            return badge.gameObject;
        }

        // ==================== 아트 도우미 ====================

        /// <summary>화면 전체 크기의 빈 묶음. 자식이 layout.json의 좌표를 그대로 쓸 수 있다.</summary>
        private static RectTransform Layer(string name, Transform parent)
        {
            RectTransform rect = Rect(name, parent);
            Stretch(rect);
            return rect;
        }

        private static void Centered(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        /// <summary>layout.json에 적힌 위치와 크기로 그림을 놓는다.</summary>
        private static RectTransform Art(Transform parent, string file)
        {
            TempArtLayout.SpriteInfo info = layout.Sprite(file);
            RectTransform rect = Rect(file.Replace('/', '_'), parent);
            var size = new Vector2(info.size_1080p[0], info.size_1080p[1]);
            Centered(rect, new Vector2(info.anchored_from_center[0], info.anchored_from_center[1]), size);
            MovePivot(rect, info);
            Paint(rect, file);
            return rect;
        }

        /// <summary>그림의 자리는 그대로 두고 회전과 크기의 기준점만 배치표의 값으로 옮긴다.</summary>
        private static void MovePivot(RectTransform rect, TempArtLayout.SpriteInfo info)
        {
            if (info.pivot_normalized == null || info.pivot_normalized.Length != 2) return;
            var pivot = new Vector2(info.pivot_normalized[0], info.pivot_normalized[1]);
            rect.anchoredPosition += Vector2.Scale(pivot - rect.pivot, rect.sizeDelta);
            rect.pivot = pivot;
        }

        private static Button ArtButton(Transform parent, string file)
        {
            RectTransform rect = Art(parent, file);
            rect.GetComponent<Image>().raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        private static RectTransform Picture(Transform parent, string name, float x, float y, float w, float h, string file)
        {
            RectTransform rect = Rect(name, parent);
            TopLeft(rect, x, y, w, h);
            Paint(rect, file);
            return rect;
        }

        private static Image Paint(RectTransform rect, string file)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = LoadArt(file);
            image.raycastTarget = false;
            if (image.sprite == null) Debug.LogError($"그림이 없습니다: {file}");
            return image;
        }

        private static RectTransform Sliced(Transform parent, string name, string file)
        {
            RectTransform rect = Rect(name, parent);
            Paint(rect, file).type = Image.Type.Sliced;
            return rect;
        }

        private static void Solid(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            RectTransform rect = Rect(name, parent);
            TopLeft(rect, x, y, w, h);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        /// <summary>그림 가장자리의 그림자만큼 부모보다 크게 편다.</summary>
        private static void Expand(RectTransform rect, float left, float top, float right, float bottom)
        {
            Stretch(rect);
            rect.offsetMin = new Vector2(-left, -bottom);
            rect.offsetMax = new Vector2(right, top);
        }

        /// <summary>네 변의 점선. 세로선은 돌려 쓰므로 길이(height)를 직접 정해야 해서 돌려준다.</summary>
        private static RectTransform[] DashedFrame(RectTransform frame, string file, float thickness, float height)
        {
            var vertical = new RectTransform[2];
            for (int i = 0; i < 2; i++)
            {
                RectTransform horizontal = Rect(i == 0 ? "Bottom" : "Top", frame);
                horizontal.anchorMin = new Vector2(0, i);
                horizontal.anchorMax = new Vector2(1, i);
                horizontal.sizeDelta = new Vector2(0, thickness);
                Paint(horizontal, file).type = Image.Type.Tiled;

                vertical[i] = Rect(i == 0 ? "Left" : "Right", frame);
                vertical[i].anchorMin = vertical[i].anchorMax = new Vector2(i, 0.5f);
                vertical[i].sizeDelta = new Vector2(height, thickness);
                vertical[i].localRotation = Quaternion.Euler(0, 0, 90);
                Paint(vertical[i], file).type = Image.Type.Tiled;
            }
            return vertical;
        }

        private static Transform Grid(Transform parent, float x, float y, int columns, float cellW, float cellH, float gapX, float gapY)
        {
            RectTransform rect = Rect("List", parent);
            TopLeft(rect, x, y, columns * (cellW + gapX) - gapX, cellH);
            var grid = rect.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(cellW, cellH);
            grid.spacing = new Vector2(gapX, gapY);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            return rect;
        }

        // ---------- 글자 ----------

        private static Text InkLabel(Transform parent, string name, float x, float y, float w, float h, int size, TextAnchor anchor)
        {
            Text text = Label(parent, name, x, y, w, h, size, anchor);
            text.font = SerifFont;
            text.color = Ink;
            BestFit(text, 10, size);
            return text;
        }

        private static void BestFit(Text text, int min, int max)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = min;
            text.resizeTextMaxSize = max;
        }

        private static void Localize(Component target, string key)
        {
            var localized = target.gameObject.AddComponent<LocalizedText>();
            Assign(localized, "config", config);
            Set(localized, "key", p => p.stringValue = key);
        }

        /// <summary>layout.json의 labels에 적힌 위치에 이름표를 놓는다.</summary>
        private static PaperLabel PaperLabelAt(Transform parent, string key, float maxWidth, Color color)
        {
            TempArtLayout.LabelInfo info = layout.labels.Find(l => l.key == key);
            return PaperLabel(parent, "Label_" + key, info.anchor == "right", info.x, info.y,
                info.rotation_deg_clockwise, maxWidth, info.sprite.Replace(".png", ""), color);
        }

        private static PaperLabel PaperLabel(Transform parent, string name, bool rightAnchored, float x, float y,
            float clockwise, float maxWidth, string file, Color color)
        {
            RectTransform rect = Sliced(parent, name, file);
            TopLeft(rect, x, y, 120, 56);
            // 글이 길어지면 고정된 쪽의 반대로 늘어난다.
            rect.pivot = new Vector2(rightAnchored ? 1 : 0, 1);
            rect.localRotation = Quaternion.Euler(0, 0, -clockwise);

            Text text = InkLabel(rect, "Text", 0, 0, 0, 0, 26, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(18, 8);
            text.rectTransform.offsetMax = new Vector2(-22, -2);
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = color;

            var label = rect.gameObject.AddComponent<PaperLabel>();
            Assign(label, "label", text);
            Set(label, "maxTextWidth", p => p.floatValue = maxWidth);
            return label;
        }

        private static void Set(Object target, string field, System.Action<SerializedProperty> write)
        {
            var serialized = new SerializedObject(target);
            write(serialized.FindProperty(field));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color color);
            return color;
        }
    }
}
