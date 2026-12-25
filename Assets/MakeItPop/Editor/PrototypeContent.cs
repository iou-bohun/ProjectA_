using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MakeItPop.EditorTools
{
    /// <summary>
    /// 의뢰, 강화, 게임 설정 에셋의 처음 내용. 이미 있는 에셋은 건드리지 않으므로
    /// 내용을 바꿀 때는 이 코드가 아니라 Data 폴더의 에셋을 Inspector에서 수정한다.
    /// </summary>
    public static class PrototypeContent
    {
        private const string Folder = PrototypeBuilder.Root + "/Data";

        public static GameConfig CreateAll()
        {
            var commissions = new List<CommissionData>
            {
                Asset<CommissionData>("Commission_01_Ovenja", FillOvenja),
                Asset<CommissionData>("Commission_02_Kang", FillKang),
                Asset<CommissionData>("Commission_03_Goyohan", FillGoyohan)
            };
            var upgrades = new List<UpgradeData>
            {
                Asset<UpgradeData>("Upgrade_ColorOrb", u => FillUpgrade(u, "color_orb", "색을 비추는 수정구",
                    "색 개수 '이상' 조건을 1개 모자라도 인정", UpgradeEffect.ColorCount, 60, 1f)),
                Asset<UpgradeData>("Upgrade_FairyTape", u => FillUpgrade(u, "fairy_tape", "요정의 줄자",
                    "크기·빈칸 비율이 5% 모자라도 인정", UpgradeEffect.SizeRatio, 80, 0.05f)),
                Asset<UpgradeData>("Upgrade_DraftBoard", u => FillUpgrade(u, "draft_board", "마법 제도판",
                    "위치와 대칭이 1칸 어긋나도 인정", UpgradeEffect.Position, 80, 1f))
            };
            return Asset<GameConfig>("GameConfig", c => FillConfig(c, commissions, upgrades));
        }

        private static T Asset<T>(string name, System.Action<T> fill) where T : ScriptableObject
        {
            string path = $"{Folder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = ScriptableObject.CreateInstance<T>();
            fill(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void FillConfig(GameConfig c, List<CommissionData> commissions, List<UpgradeData> upgrades)
        {
            c.commissions = commissions;
            c.upgrades = upgrades;
            c.stringTable = AssetDatabase.LoadAssetAtPath<TextAsset>($"{Folder}/strings.csv");
            c.colors = new List<ColorOption>
            {
                Color("black", "#3a2c3a"), Color("white", "#fffaf0"), Color("red", "#e2504a"), Color("orange", "#f58f3c"),
                Color("yellow", "#fbc93d"), Color("green", "#6fae52"), Color("blue", "#4a80b8"), Color("purple", "#7d4f8c"),
                Color("gold", "#c0942f"), Color("brown", "#8a5638")
            };
            c.fonts = new List<FontOption>
            {
                Font("normal", "font.regular", 2, "NotoSansKR-Regular.otf"),
                Font("serif", "font.serif", 1, "NotoSerifKR-Bold.otf"),
                Font("heavy", "font.heavy", 3, "BlackHanSans-Regular.ttf")
            };
        }

        // ---------- 1번 의뢰: 모호한 말을 조건으로 바꾸기 ----------
        private static void FillOvenja(CommissionData c)
        {
            Client(c, "ovenja", "q1", "용 화덕 빵집 주인", "#E39A5B");
            c.idleReactionKey = "q1.react_worried";
            c.bodySprite = PrototypeBuilder.LoadArt("client/ovenja_body");
            c.faces = Faces("client/ovenja_face_");
            Reward(c, 0, 100);
            c.pictures = new List<PictureOption>
            {
                Picture("bread", "q1.pic_bread", 12, 8, "poster/item_bread", "orange"),
                Picture("dragon", "q1.pic_dragon", 8, 8, "poster/item_dragon", "green"),
                Picture("flag", "q1.pic_flags", 20, 3, "poster/item_flags", "yellow")
            };
            c.phrases = new List<PhraseOption>
            {
                Phrase("shop", "q1.phrase_shop", 12, 3), Phrase("fresh", "q1.phrase_fresh", 10, 2),
                Phrase("fire", "q1.phrase_fire", 14, 2)
            };
            c.interviewEntries = new List<InterviewEntry>
            {
                Entry(ClueSource.Background, "벽의 그림", "벽 하나를 커다란 빵 그림이 거의 다 채우고 있다.", "q1.clue_wall"),
                Entry(ClueSource.Background, "선반의 소품", "빨강, 노랑, 초록, 보라… 선반마다 알록달록한 소품이 놓여 있다.", "q1.clue_props"),
                Entry(ClueSource.Background, "용 화덕", "작은 용이 화덕 안에서 졸고 있다. 따뜻하다."),
                Press(ClueSource.ClientTalk, "“팝하게”가 무슨 뜻인가요?", "“팝하게는… 팝하게죠! 딱 보면 신나는 거 있잖아요!”",
                    "“지난 축제 때 걸린 깃발 봤어요? 색이 하나둘이 아니라 잔뜩! 딱 그런 느낌이요!”", "q1.clue_festival"),
                Entry(ClueSource.ClientTalk, "가게 자랑을 해 주세요", "“우리 집은 용이 직접 불을 때요! 불 조절은 좀… 용 마음이지만요.”"),
                Entry(ClueSource.News, "옆 마을 빵집 소식", "“옆 마을 빵집이 ‘푸른 달 빵’을 내놓았다가 사흘 만에 접었다 하오!”", "q1.clue_bluemoon"),
                Entry(ClueSource.Rumor, "우물가의 소문", "“오븐자 씨가 그러던데, 파란 빵은 보기만 해도 식욕이 떨어진대.”", "q1.clue_rumor")
            };
            c.conditions = new List<DesignCondition>
            {
                Condition(ConditionType.MinColorCount, "", 4, 0f, "색 계열 4개 이상", "q1.good_colors", "q1.bad_colors"),
                Condition(ConditionType.MinPictureRatio, "bread", 0, 0.3f, "빵 그림이 벽보의 30% 이상", "q1.good_bread", "q1.bad_bread"),
                Condition(ConditionType.ForbidColor, "blue", 0, 0f, "파란색 쓰지 않기", "q1.good_noblue", "q1.bad_noblue")
            };
        }

        // ---------- 2번 의뢰: 충돌하는 요구를 함께 만족시키기 ----------
        private static void FillKang(CommissionData c)
        {
            Client(c, "kang", "q2", "용기사 훈련장 교관", "#6E7480");
            Reward(c, 10, 130);
            c.pictures = new List<PictureOption>
            {
                Picture("knight", "q2.pic_knight", 8, 12), Picture("dragon", "q2.pic_dragon", 8, 8), Picture("dumbbell", "q2.pic_dumbbell", 6, 4)
            };
            c.phrases = new List<PhraseOption>
            {
                Phrase("gym", "q2.phrase_gym", 12, 3), Phrase("free", "q2.phrase_free", 10, 2),
                Phrase("strong", "q2.phrase_strong", 14, 2), Phrase("noble", "q2.phrase_noble", 10, 2)
            };
            c.interviewEntries = new List<InterviewEntry>
            {
                Entry(ClueSource.Background, "갑옷과 용 안장", "잘 닦인 갑옷과 용 안장. 검정과 금색 말고 다른 색은 보이지 않는다.", "q2.clue_armor"),
                Entry(ClueSource.Background, "벽의 구호", "“한 번 더!” “포기 금지!” 전부 두꺼운 글씨로만 쓰여 있다.", "q2.clue_slogan"),
                Entry(ClueSource.Background, "줄지어 걸린 초상화", "역대 교관의 초상화들. 이상하게 모두 오른쪽 얼굴만 보인다.", "q2.clue_portrait"),
                Press(ClueSource.ClientTalk, "고급스러운데 세게요?", "“그래! 우아한 주먹! 모르겠나?”",
                    "“그리고 벽보에 사람이 서면 자리는 오른쪽이야. 왼쪽은 용이 날개를 펴는 자리니까!”", "q2.clue_side"),
                Entry(ClueSource.ClientTalk, "수련은 어떤가요?", "“첫날은 울고, 둘째 날은 웃지. 내가 말이야.”"),
                Entry(ClueSource.News, "경쟁 훈련장 소식", "“강 건너 훈련장이 첫 수련을 무료로 열어 사람이 구름처럼 몰렸다 하오!”", "q2.clue_rival"),
                Entry(ClueSource.Rumor, "대장간의 소문", "“강 교관이 ‘우리도 공짜로 한 번 보여 주면 될 텐데’ 하고 중얼거리더군.”", "q2.clue_free")
            };
            c.conditions = new List<DesignCondition>
            {
                Condition(ConditionType.MaxColorCount, "", 2, 0f, "색 2개 이하", "q2.good_colors", "q2.bad_colors"),
                Condition(ConditionType.HeaviestFont, "", 0, 0f, "모든 문구에 가장 굵은 글씨체", "q2.good_font", "q2.bad_font"),
                Condition(ConditionType.RequirePhrase, "free", 0, 0f, "“첫 수련 무료” 문구 넣기", "q2.good_free", "q2.bad_free"),
                Condition(ConditionType.PictureOnRight, "knight", 0, 0f, "인물 그림은 오른쪽 절반에", "q2.good_right", "q2.bad_right")
            };
        }

        // ---------- 3번 의뢰: 말보다 환경을 읽기 ----------
        private static void FillGoyohan(CommissionData c)
        {
            Client(c, "goyohan", "q3", "마법 유물점 주인", "#8C86A8");
            Reward(c, 20, 160);
            c.pictures = new List<PictureOption>
            {
                Picture("relic", "q3.pic_relic", 6, 8), Picture("candle", "q3.pic_candle", 2, 6), Picture("scroll", "q3.pic_scroll", 6, 4)
            };
            c.phrases = new List<PhraseOption>
            {
                Phrase("shop", "q3.phrase_shop", 6, 2), Phrase("silence", "q3.phrase_silence", 14, 2),
                Phrase("sale", "q3.phrase_sale", 10, 2), Phrase("visit", "q3.phrase_visit", 12, 2)
            };
            c.interviewEntries = new List<InterviewEntry>
            {
                Entry(ClueSource.Background, "넓은 진열장", "커다란 진열장에 유물이 딱 하나 놓여 있다. 나머지는 텅 비었다.", "q3.clue_empty"),
                Entry(ClueSource.Background, "두루마리 더미", "두루마리마다 빨간 밀랍 인장만 천으로 가려 두었다.", "q3.clue_red"),
                Entry(ClueSource.Background, "마법 촛대", "왼쪽과 오른쪽에 똑같은 촛대가 똑같은 간격으로 서 있다.", "q3.clue_candle"),
                Entry(ClueSource.Background, "나무 이름패", "돋보기를 대고서야 ‘고요한 유물점’이라는 글씨가 읽힌다.", "q3.clue_sign"),
                Entry(ClueSource.ClientTalk, "어떤 느낌을 원하세요?", "“…….” 고요한은 찻잔만 바라본다."),
                Entry(ClueSource.News, "유물 경매 소식", "“어젯밤 경매장에 조용한 손님이 나타나 가장 오래된 항아리를 사 갔다 하오!”"),
                Entry(ClueSource.Rumor, "단골의 소문", "“그 집은 값을 깎는 손님은 돌려보낸다더라.”", "q3.clue_sale")
            };
            c.conditions = new List<DesignCondition>
            {
                Condition(ConditionType.MinEmptyRatio, "", 0, 0.5f, "빈칸 50% 이상", "q3.good_empty", "q3.bad_empty"),
                Condition(ConditionType.ForbidColor, "red", 0, 0f, "빨간색 쓰지 않기", "q3.good_nored", "q3.bad_nored"),
                Condition(ConditionType.Symmetry, "", 0, 0f, "좌우 대칭", "q3.good_symmetry", "q3.bad_symmetry"),
                Condition(ConditionType.ForbidPhrase, "sale", 0, 0f, "“할인” 문구 쓰지 않기", "q3.good_nosale", "q3.bad_nosale"),
                Condition(ConditionType.SmallestPhrase, "shop", 0, 0f, "가게 이름을 문구 중 가장 작게", "q3.good_small", "q3.bad_small")
            };
        }

        // ---------- 작성을 줄여 주는 함수 ----------

        // 이름과 의뢰의 말은 문구 표의 "q1.client", "q1.request"처럼 의뢰마다 같은 규칙의 key를 쓴다.
        private static void Client(CommissionData c, string id, string keyPrefix, string job, string color)
        {
            c.id = id; c.clientJob = job; c.clientColor = PrototypeBuilder.Hex(color);
            c.clientNameKey = keyPrefix + ".client"; c.requestKey = keyPrefix + ".request";
        }

        private static List<ClientFace> Faces(string filePrefix)
        {
            TempArtLayout layout = TempArtLayout.Load();
            var faces = new List<ClientFace>();
            foreach (ClientMood mood in System.Enum.GetValues(typeof(ClientMood)))
            {
                string file = filePrefix + mood.ToString().ToLowerInvariant();
                float[] position = layout.Sprite(file).anchored_from_center;
                faces.Add(new ClientFace
                {
                    mood = mood, sprite = PrototypeBuilder.LoadArt(file), position = new Vector2(position[0], position[1])
                });
            }
            return faces;
        }

        private static void Reward(CommissionData c, int requiredReputation, int money)
        {
            c.requiredReputation = requiredReputation; c.fullMoney = money;
        }

        private static InterviewEntry Entry(ClueSource source, string label, string text, string clue = "") =>
            new InterviewEntry { source = source, label = label, text = text, pressText = "", clueKey = clue };

        private static InterviewEntry Press(ClueSource source, string label, string text, string press, string clue) =>
            new InterviewEntry { source = source, label = label, text = text, pressText = press, clueKey = clue };

        private static PictureOption Picture(string id, string labelKey, int w, int h, string file = null, string sampleColor = "") =>
            new PictureOption
            {
                id = id, labelKey = labelKey, defaultSize = new Vector2Int(w, h), sampleColorId = sampleColor,
                sprite = file == null ? null : PrototypeBuilder.LoadArt(file + "_tint"),
                detailSprite = file == null ? null : PrototypeBuilder.LoadArt(file + "_detail")
            };

        private static PhraseOption Phrase(string id, string textKey, int w, int h) =>
            new PhraseOption { id = id, textKey = textKey, defaultSize = new Vector2Int(w, h) };

        private static DesignCondition Condition(ConditionType type, string target, int count, float ratio,
            string description, string good, string bad) =>
            new DesignCondition
            {
                type = type, targetId = target, count = count, ratio = ratio,
                description = description, goodReactionKey = good, badReactionKey = bad
            };

        private static void FillUpgrade(UpgradeData u, string id, string name, string description,
            UpgradeEffect effect, int cost, float amount)
        {
            u.id = id; u.displayName = name; u.description = description;
            u.effect = effect; u.cost = cost; u.amountPerLevel = amount;
        }

        private static ColorOption Color(string id, string hex) =>
            new ColorOption
            {
                id = id, labelKey = "color." + id, color = PrototypeBuilder.Hex(hex),
                potSprite = PrototypeBuilder.LoadArt("popup/pot_" + id)
            };

        private static FontOption Font(string id, string labelKey, int weight, string file) =>
            new FontOption { id = id, labelKey = labelKey, weight = weight, font = PrototypeBuilder.LoadFont(file) };
    }
}