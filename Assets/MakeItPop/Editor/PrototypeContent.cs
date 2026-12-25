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
            c.colors = new List<ColorOption>
            {
                Color("black", "검정", "#2B2B2B"), Color("white", "하양", "#FFFFFF"),
                Color("red", "빨강", "#D9483B"), Color("orange", "주황", "#EE8A35"),
                Color("yellow", "노랑", "#F4D03F"), Color("green", "초록", "#4FA35A"),
                Color("blue", "파랑", "#3D78C9"), Color("purple", "보라", "#8A5AB5"),
                Color("gold", "금색", "#B8902F"), Color("brown", "갈색", "#85563A")
            };
            c.fonts = new List<FontOption>
            {
                Font("normal", "보통 글씨체", FontStyle.Normal, 2, "Malgun Gothic", "Arial"),
                Font("serif", "명조 글씨체", FontStyle.Normal, 1, "Batang", "Malgun Gothic"),
                Font("heavy", "굵은 글씨체", FontStyle.Bold, 3, "Malgun Gothic", "Arial")
            };
        }

        // ---------- 1번 의뢰: 모호한 말을 조건으로 바꾸기 ----------
        private static void FillOvenja(CommissionData c)
        {
            Client(c, "ovenja", "오븐자", "용 화덕 빵집 주인", "더 팝하게 해주세요!", "#E39A5B");
            Reward(c, 0, 100);
            c.pictures = new List<PictureOption>
            {
                Picture("bread", "빵", 8, 8), Picture("dragon", "화덕 용", 6, 6), Picture("flag", "축제 깃발", 4, 4)
            };
            c.phrases = new List<PhraseOption>
            {
                Phrase("shop", "용 화덕 빵집", 12, 3), Phrase("fresh", "갓 구운 빵!", 10, 2),
                Phrase("fire", "용의 불로 구웠습니다", 14, 2)
            };
            c.interviewEntries = new List<InterviewEntry>
            {
                Entry(ClueSource.Background, "벽의 그림", "벽 하나를 커다란 빵 그림이 거의 다 채우고 있다.", "벽을 커다란 빵 그림이 채우고 있다."),
                Entry(ClueSource.Background, "선반의 소품", "빨강, 노랑, 초록, 보라… 선반마다 알록달록한 소품이 놓여 있다.", "선반의 소품은 색이 모두 다르다."),
                Entry(ClueSource.Background, "용 화덕", "작은 용이 화덕 안에서 졸고 있다. 따뜻하다."),
                Press(ClueSource.ClientTalk, "“팝하게”가 무슨 뜻인가요?", "“팝하게는… 팝하게죠! 딱 보면 신나는 거 있잖아요!”",
                    "“지난 축제 때 걸린 깃발 봤어요? 색이 하나둘이 아니라 잔뜩! 딱 그런 느낌이요!”", "색이 잔뜩 들어간 축제 깃발을 좋아했다."),
                Entry(ClueSource.ClientTalk, "가게 자랑을 해 주세요", "“우리 집은 용이 직접 불을 때요! 불 조절은 좀… 용 마음이지만요.”"),
                Entry(ClueSource.News, "옆 마을 빵집 소식", "“옆 마을 빵집이 ‘푸른 달 빵’을 내놓았다가 사흘 만에 접었다 하오!”", "옆 마을의 푸른 빵은 사흘 만에 사라졌다."),
                Entry(ClueSource.Rumor, "우물가의 소문", "“오븐자 씨가 그러던데, 파란 빵은 보기만 해도 식욕이 떨어진대.”", "“파란 빵은 식욕이 떨어진다”고 말했다고 한다.")
            };
            c.conditions = new List<DesignCondition>
            {
                Condition(ConditionType.MinColorCount, "", 4, 0f, "색 계열 4개 이상", "“와, 신난다!”", "“어라, 좀 심심해졌는데요?”"),
                Condition(ConditionType.MinPictureRatio, "bread", 0, 0.3f, "빵 그림이 벽보의 30% 이상", "“벌써 배고파져요!”", "“주인공이 어디 갔죠?”"),
                Condition(ConditionType.ForbidColor, "blue", 0, 0f, "파란색 쓰지 않기", "“음, 먹음직스러워요.”", "“으… 갑자기 입맛이 없네요.”")
            };
        }

        // ---------- 2번 의뢰: 충돌하는 요구를 함께 만족시키기 ----------
        private static void FillKang(CommissionData c)
        {
            Client(c, "kang", "강근육", "용기사 훈련장 교관", "고급스럽게, 근데 세게!", "#6E7480");
            Reward(c, 10, 130);
            c.pictures = new List<PictureOption>
            {
                Picture("knight", "용기사", 8, 12), Picture("dragon", "훈련용 용", 8, 8), Picture("dumbbell", "무쇠 아령", 6, 4)
            };
            c.phrases = new List<PhraseOption>
            {
                Phrase("gym", "용기사 훈련장", 12, 3), Phrase("free", "첫 수련 무료", 10, 2),
                Phrase("strong", "근육은 배신하지 않는다", 14, 2), Phrase("noble", "품격 있는 단련", 10, 2)
            };
            c.interviewEntries = new List<InterviewEntry>
            {
                Entry(ClueSource.Background, "갑옷과 용 안장", "잘 닦인 갑옷과 용 안장. 검정과 금색 말고 다른 색은 보이지 않는다.", "갑옷과 용 안장은 검정과 금색뿐이다."),
                Entry(ClueSource.Background, "벽의 구호", "“한 번 더!” “포기 금지!” 전부 두꺼운 글씨로만 쓰여 있다.", "벽의 구호는 모두 굵은 글씨다."),
                Entry(ClueSource.Background, "줄지어 걸린 초상화", "역대 교관의 초상화들. 이상하게 모두 오른쪽 얼굴만 보인다.", "초상화 속 인물은 늘 오른쪽 얼굴만 보인다."),
                Press(ClueSource.ClientTalk, "고급스러운데 세게요?", "“그래! 우아한 주먹! 모르겠나?”",
                    "“그리고 벽보에 사람이 서면 자리는 오른쪽이야. 왼쪽은 용이 날개를 펴는 자리니까!”", "사람이 서는 자리는 오른쪽이라고 했다."),
                Entry(ClueSource.ClientTalk, "수련은 어떤가요?", "“첫날은 울고, 둘째 날은 웃지. 내가 말이야.”"),
                Entry(ClueSource.News, "경쟁 훈련장 소식", "“강 건너 훈련장이 첫 수련을 무료로 열어 사람이 구름처럼 몰렸다 하오!”", "경쟁 훈련장이 무료 행사로 붐빈다."),
                Entry(ClueSource.Rumor, "대장간의 소문", "“강 교관이 ‘우리도 공짜로 한 번 보여 주면 될 텐데’ 하고 중얼거리더군.”", "공짜로 보여 주면 된다고 중얼거렸다고 한다.")
            };
            c.conditions = new List<DesignCondition>
            {
                Condition(ConditionType.MaxColorCount, "", 2, 0f, "색 2개 이하", "“절제된 멋이군.”", "“서커스단이 왔나?”"),
                Condition(ConditionType.HeaviestFont, "", 0, 0f, "모든 문구에 가장 굵은 글씨체", "“글씨에 근육이 붙었어!”", "“글씨가 밥을 굶었나?”"),
                Condition(ConditionType.RequirePhrase, "free", 0, 0f, "“첫 수련 무료” 문구 넣기", "“이러면 저쪽에 안 지지!”", "“건너편으로 다 가겠군…”"),
                Condition(ConditionType.PictureOnRight, "knight", 0, 0f, "인물 그림은 오른쪽 절반에", "“그래, 거기가 내 자리야!”", "“거긴 용 날개에 맞는 자리인데.”")
            };
        }

        // ---------- 3번 의뢰: 말보다 환경을 읽기 ----------
        private static void FillGoyohan(CommissionData c)
        {
            Client(c, "goyohan", "고요한", "마법 유물점 주인", "그냥… 알아서 해주세요.", "#8C86A8");
            Reward(c, 20, 160);
            c.pictures = new List<PictureOption>
            {
                Picture("relic", "유물 항아리", 6, 8), Picture("candle", "마법 촛대", 2, 6), Picture("scroll", "두루마리", 6, 4)
            };
            c.phrases = new List<PhraseOption>
            {
                Phrase("shop", "고요한 유물점", 6, 2), Phrase("silence", "오래된 것은 말이 없다", 14, 2),
                Phrase("sale", "전 품목 할인", 10, 2), Phrase("visit", "조용히 들러 주세요", 12, 2)
            };
            c.interviewEntries = new List<InterviewEntry>
            {
                Entry(ClueSource.Background, "넓은 진열장", "커다란 진열장에 유물이 딱 하나 놓여 있다. 나머지는 텅 비었다.", "넓은 진열장에 유물이 하나뿐이다."),
                Entry(ClueSource.Background, "두루마리 더미", "두루마리마다 빨간 밀랍 인장만 천으로 가려 두었다.", "두루마리의 빨간 인장만 가려져 있다."),
                Entry(ClueSource.Background, "마법 촛대", "왼쪽과 오른쪽에 똑같은 촛대가 똑같은 간격으로 서 있다.", "촛대가 양쪽에 똑같이 짝을 맞춰 서 있다."),
                Entry(ClueSource.Background, "나무 이름패", "돋보기를 대고서야 ‘고요한 유물점’이라는 글씨가 읽힌다.", "가게 이름패는 돋보기로 봐야 읽힌다."),
                Entry(ClueSource.ClientTalk, "어떤 느낌을 원하세요?", "“…….” 고요한은 찻잔만 바라본다."),
                Entry(ClueSource.News, "유물 경매 소식", "“어젯밤 경매장에 조용한 손님이 나타나 가장 오래된 항아리를 사 갔다 하오!”"),
                Entry(ClueSource.Rumor, "단골의 소문", "“그 집은 값을 깎는 손님은 돌려보낸다더라.”", "값을 깎는 손님은 돌려보낸다고 한다.")
            };
            c.conditions = new List<DesignCondition>
            {
                Condition(ConditionType.MinEmptyRatio, "", 0, 0.5f, "빈칸 50% 이상", "“…숨 쉴 틈이 있네요.”", "“…답답합니다.”"),
                Condition(ConditionType.ForbidColor, "red", 0, 0f, "빨간색 쓰지 않기", "“…눈이 편합니다.”", "“…그 색은 좀.”"),
                Condition(ConditionType.Symmetry, "", 0, 0f, "좌우 대칭", "“…가지런하군요.”", "“…기울어 보입니다.”"),
                Condition(ConditionType.ForbidPhrase, "sale", 0, 0f, "“할인” 문구 쓰지 않기", "“…품위가 있네요.”", "“…돌아가 주시겠어요?”"),
                Condition(ConditionType.SmallestPhrase, "shop", 0, 0f, "가게 이름을 문구 중 가장 작게", "“…그 정도면 충분합니다.”", "“…이름이 너무 시끄럽습니다.”")
            };
        }

        // ---------- 작성을 줄여 주는 함수 ----------

        private static void Client(CommissionData c, string id, string name, string job, string request, string color)
        {
            c.id = id; c.clientName = name; c.clientJob = job; c.requestLine = request; c.clientColor = Hex(color);
        }

        private static void Reward(CommissionData c, int requiredReputation, int money)
        {
            c.requiredReputation = requiredReputation; c.fullMoney = money;
        }

        private static InterviewEntry Entry(ClueSource source, string label, string text, string clue = "") =>
            new InterviewEntry { source = source, label = label, text = text, pressText = "", clueFact = clue };

        private static InterviewEntry Press(ClueSource source, string label, string text, string press, string clue) =>
            new InterviewEntry { source = source, label = label, text = text, pressText = press, clueFact = clue };

        private static PictureOption Picture(string id, string label, int w, int h) =>
            new PictureOption { id = id, label = label, defaultSize = new Vector2Int(w, h) };

        private static PhraseOption Phrase(string id, string text, int w, int h) =>
            new PhraseOption { id = id, text = text, defaultSize = new Vector2Int(w, h) };

        private static DesignCondition Condition(ConditionType type, string target, int count, float ratio,
            string description, string good, string bad) =>
            new DesignCondition
            {
                type = type, targetId = target, count = count, ratio = ratio,
                description = description, goodReaction = good, badReaction = bad
            };

        private static void FillUpgrade(UpgradeData u, string id, string name, string description,
            UpgradeEffect effect, int cost, float amount)
        {
            u.id = id; u.displayName = name; u.description = description;
            u.effect = effect; u.cost = cost; u.amountPerLevel = amount;
        }

        private static ColorOption Color(string id, string label, string hex) =>
            new ColorOption { id = id, label = label, color = Hex(hex) };

        private static FontOption Font(string id, string label, FontStyle style, int weight, params string[] names) =>
            new FontOption { id = id, label = label, style = style, weight = weight, osFontNames = names };

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color color);
            return color;
        }
    }
}
