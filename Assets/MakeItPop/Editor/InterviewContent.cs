using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MakeItPop.EditorTools
{
    /// <summary>
    /// 용 화덕 빵집 인터뷰의 처음 내용. 이미 있는 에셋은 건드리지 않으므로
    /// 대화를 바꿀 때는 이 코드가 아니라 Data/Interview_01_Bakery를 Inspector에서 수정한다.
    /// </summary>
    public static class InterviewContent
    {
        // Commission_01_Ovenja의 Interview Entries 순서
        private const int Wall = 0, Props = 1, Oven = 2, Pop = 3, Brag = 4, News = 5, Rumor = 6;

        public static InterviewScreenData CreateBakery()
        {
            const string path = PrototypeBuilder.Root + "/Data/Interview_01_Bakery.asset";
            var existing = AssetDatabase.LoadAssetAtPath<InterviewScreenData>(path);
            if (existing != null) return existing;

            var data = ScriptableObject.CreateInstance<InterviewScreenData>();
            data.titleKey = "q1.title";
            data.shopPrefab = PrototypeBuilder.InterviewShopPrefab();
            data.marginColor = PrototypeBuilder.Hex("#235a57");
            data.me = Person("designer", "q1.name_designer");
            data.people = new List<InterviewPerson>
            {
                Person("ovenja", "q1.client"), Person("herald", "q1.name_herald"), Person("villager", "q1.name_neighbor")
            };
            data.talks = Talks();
            AssetDatabase.CreateAsset(data, path);
            return data;
        }

        private static List<InterviewTalk> Talks() => new List<InterviewTalk>
        {
            // ---------- 오븐자와 대화 ----------
            Menu(Talk("owner", "ovenja", null, Other(InterviewFace.Worried, "q1.talk_owner"))),
            Menu(Talk("again", "ovenja", null, Other(InterviewFace.Happy, "q1.talk_again"))),
            Choices(Talk("pop", "ovenja", null, Other(InterviewFace.Delighted, Pop)),
                Choice("ui.press", "press"), Choice("ui.talk_other", "again")),
            Then("again", Talk("press", "ovenja", null,
                Me(InterviewFace.Think, "q1.talk_press"),
                Clue(Pop, Press(Other(InterviewFace.Delighted, Pop))))),
            Then("again", Talk("brag", "ovenja", null, Other(InterviewFace.Happy, Brag))),

            // ---------- 물건과 이웃 ----------
            NoCard(Talk("painting", "ovenja", "interview/scene/painting",
                Me(InterviewFace.Think, Wall), Clue(Wall, Other(InterviewFace.Delighted, "q1.talk_painting")))),
            Talk("props", "ovenja", "interview/scene/shelf_props",
                Me(InterviewFace.Think, Props), Clue(Props, Other(InterviewFace.Happy, "q1.talk_props"))),
            Talk("oven", "ovenja", "interview/scene/baby_dragon",
                Me(InterviewFace.Neutral, Oven), Other(InterviewFace.Worried, "q1.talk_oven")),
            NoCard(Talk("news", "herald", "interview/scene/news_bluemoon",
                Me(InterviewFace.Neutral, "q1.talk_news"), Clue(News, Other(InterviewFace.Neutral, News)))),
            Talk("rumor", "villager", null,
                Me(InterviewFace.Think, "q1.talk_rumor"), Clue(Rumor, Other(InterviewFace.Neutral, Rumor))),
            Talk("sacks", "", "interview/scene/flour_sacks", Me(InterviewFace.Neutral, "q1.talk_sacks")),
            Talk("bread", "", "interview/scene/baguette_barrel", Me(InterviewFace.Neutral, "q1.talk_bread"))
        };

        // ---------- 작성을 줄여 주는 함수 ----------

        private static InterviewPerson Person(string id, string nameKey) =>
            new InterviewPerson { id = id, nameKey = nameKey, prefab = PrototypeBuilder.InterviewPersonPrefab(id) };

        private static InterviewTalk Talk(string id, string person, string item, params InterviewLine[] lines) =>
            new InterviewTalk
            {
                id = id, personId = person, item = item == null ? null : PrototypeBuilder.LoadArt(item),
                lines = new List<InterviewLine>(lines)
            };

        private static InterviewLine Me(InterviewFace face, string key) => new InterviewLine { byMe = true, face = face, textKey = key };
        private static InterviewLine Me(InterviewFace face, int entry) => new InterviewLine { byMe = true, face = face, entry = entry };
        private static InterviewLine Other(InterviewFace face, string key) => new InterviewLine { face = face, textKey = key };
        private static InterviewLine Other(InterviewFace face, int entry) => new InterviewLine { face = face, entry = entry };
        private static InterviewLine Clue(int entry, InterviewLine line) { line.clueEntry = entry; return line; }
        private static InterviewLine Press(InterviewLine line) { line.usePressText = true; return line; }

        private static InterviewTalk NoCard(InterviewTalk talk) { talk.itemOnCard = false; return talk; }
        private static InterviewTalk Then(string next, InterviewTalk talk) { talk.nextTalkId = next; return talk; }

        private static InterviewTalk Choices(InterviewTalk talk, params InterviewChoice[] choices)
        {
            talk.choices = new List<InterviewChoice>(choices);
            return talk;
        }

        private static InterviewTalk Menu(InterviewTalk talk) => Choices(talk,
            new InterviewChoice { entry = Pop, nextTalkId = "pop" },
            new InterviewChoice { entry = Brag, nextTalkId = "brag" },
            Choice("ui.talk_end", ""));

        private static InterviewChoice Choice(string key, string next) => new InterviewChoice { labelKey = key, nextTalkId = next };
    }
}
