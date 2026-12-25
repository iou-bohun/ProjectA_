using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MakeItPop.Tests
{
    /// <summary>실제 의뢰 데이터로 채점, 보상, 강화 규칙을 확인한다.</summary>
    public class ScoringTests
    {
        private GameConfig config;
        private PosterDesign design;

        [SetUp]
        public void SetUp()
        {
            config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/MakeItPop/Data/GameConfig.asset");
            design = new PosterDesign(config.gridWidth, config.gridHeight);
            GameSession.ResetSession();
        }

        [TearDown]
        public void TearDown() => GameSession.ResetSession();

        private void Picture(string id, string color, int x, int y, int w, int h) =>
            design.items.Add(new PosterItem { kind = ItemKind.Picture, optionId = id, colorId = color, rect = new RectInt(x, y, w, h) });

        private void Phrase(string id, string color, string font, int x, int y, int w, int h) =>
            design.items.Add(new PosterItem { kind = ItemKind.Phrase, optionId = id, colorId = color, fontId = font, rect = new RectInt(x, y, w, h) });

        // 의뢰의 조건을 순서대로 만족 여부(O/X)로 돌려준다.
        private string Judge(int commission, ScoringTolerance tolerance = default)
        {
            string marks = "";
            foreach (ConditionResult r in DesignEvaluator.Evaluate(design, config.commissions[commission], config, tolerance))
                marks += r.satisfied ? "O" : "X";
            return marks;
        }

        [Test]
        public void EmptyPoster_SatisfiesNothing()
        {
            Assert.AreEqual("XXX", Judge(0));
            Assert.AreEqual("XXXX", Judge(1));
            Assert.AreEqual("XXXXX", Judge(2));
        }

        [Test]
        public void Ovenja_PerfectAndBroken()
        {
            Picture("bread", "orange", 0, 0, 12, 14); // 168칸 = 정확히 30%
            Phrase("shop", "red", "normal", 0, 15, 12, 3);
            Phrase("fresh", "green", "normal", 0, 19, 10, 2);
            Picture("flag", "yellow", 14, 0, 4, 4);
            Assert.AreEqual("OOO", Judge(0));

            design.items[3].colorId = "blue";
            Assert.AreEqual("OOX", Judge(0));

            design.items[3].colorId = "red"; // 색이 3개로 줄어든다
            Assert.AreEqual("XOO", Judge(0));

            design.items[0].rect = new RectInt(0, 0, 12, 13); // 27.9%
            Assert.AreEqual("XXO", Judge(0));
            Assert.AreEqual("OOO", Judge(0, new ScoringTolerance { colorCount = 1, ratio = 0.05f }));
        }

        [Test]
        public void OverlappingPictures_AreCountedOnce()
        {
            Picture("bread", "red", 0, 0, 12, 7);
            Picture("bread", "red", 0, 0, 12, 7);
            Assert.AreEqual(84, design.CountCoveredCells(i => true));
        }

        [Test]
        public void Kang_PerfectAndBroken()
        {
            Picture("knight", "black", 10, 4, 8, 12);
            Phrase("free", "gold", "heavy", 0, 20, 10, 2);
            Assert.AreEqual("OOOO", Judge(1));

            design.items[0].rect.x = 9; // 가운데 선을 한 칸 넘음
            Assert.AreEqual("OOOX", Judge(1));
            Assert.AreEqual("OOOO", Judge(1, new ScoringTolerance { position = 1 }));

            design.items[0].rect.x = 10;
            Phrase("gym", "red", "normal", 0, 0, 12, 3);
            Assert.AreEqual("XXOO", Judge(1));
            // 색 개수 강화는 상한 조건을 완화하지 않는다.
            Assert.AreEqual("XXOO", Judge(1, new ScoringTolerance { colorCount = 1 }));
        }

        [Test]
        public void Goyohan_PerfectAndBroken()
        {
            Picture("relic", "purple", 7, 8, 6, 8);
            Picture("candle", "black", 2, 8, 2, 6);
            Picture("candle", "black", 16, 8, 2, 6);
            Phrase("silence", "black", "serif", 3, 20, 14, 2);
            Phrase("shop", "black", "serif", 7, 24, 6, 2);
            Assert.AreEqual("OOOOO", Judge(2));

            design.items[2].rect.x = 15; // 촛대 하나가 한 칸 어긋남
            Assert.AreEqual("OOXOO", Judge(2));
            Assert.AreEqual("OOOOO", Judge(2, new ScoringTolerance { position = 1 }));

            Phrase("sale", "red", "serif", 9, 26, 2, 2); // 할인, 빨강, 가게 이름보다 작음
            Assert.AreEqual("OXXXX", Judge(2));
        }

        [Test]
        public void Reward_PartialAndPenalty()
        {
            CommissionData c = config.commissions[0]; // 조건 3개
            Assert.AreEqual(0, RewardCalculator.Reputation(c, 0));
            Assert.GreaterOrEqual(RewardCalculator.Reputation(c, 1), c.guaranteedReputation);
            Assert.AreEqual(c.fullReputation, RewardCalculator.Reputation(c, 3));

            Assert.AreEqual(c.fullMoney, RewardCalculator.Money(c, 3, 1, config)); // 첫 채점은 무료
            Assert.AreEqual(Mathf.RoundToInt(c.fullMoney * 0.8f), RewardCalculator.Money(c, 3, 3, config));
            Assert.AreEqual(0, RewardCalculator.Money(c, 3, 100, config));
        }

        [Test]
        public void Retry_PaysOnlyImprovement_AndUnlocksNext()
        {
            GameSession session = GameSession.Get(config);
            CommissionData first = config.commissions[0];
            Assert.IsFalse(session.Accept(config.commissions[1]), "평판이 없으면 2번 의뢰는 잠겨 있어야 한다");

            Picture("bread", "orange", 0, 0, 12, 14); // 3개 중 2개 만족
            session.Submit(design, 0, false);
            int partial = Mathf.RoundToInt(first.fullMoney * 2f / 3f);
            Assert.AreEqual(partial, session.Money);
            Assert.IsTrue(session.IsUnlocked(config.commissions[1]), "일부만 맞혀도 다음 의뢰가 열려야 한다");

            session.Submit(design, 0, false);
            Assert.AreEqual(partial, session.Money, "같은 결과를 반복해도 돈이 늘지 않아야 한다");

            Phrase("shop", "red", "normal", 0, 15, 12, 3);
            Phrase("fresh", "green", "normal", 0, 19, 10, 2);
            Phrase("fire", "purple", "normal", 0, 22, 14, 2);
            session.Submit(design, 0, false);
            Assert.AreEqual(first.fullMoney, session.Money);
            Assert.AreEqual(first.fullReputation, session.Reputation);
        }

        /// <summary>기획서 규칙: 단서 없는 조건은 억울한 실패가 되므로 조건 수만큼은 단서가 있어야 한다.</summary>
        [Test]
        public void EveryCommission_HasEnoughClues()
        {
            foreach (CommissionData c in config.commissions)
                Assert.GreaterOrEqual(c.TotalClueCount, c.conditions.Count, c.id);
        }

        /// <summary>의뢰와 설정에 적힌 문구 key가 모두 표에 있고, 글꼴과 그림이 연결되어 있어야 한다.</summary>
        [Test]
        public void EveryTextKey_ExistsInStringTable()
        {
            var table = new StringTable(config.stringTable.text, "ko");
            var keys = new System.Collections.Generic.List<string>();
            foreach (ColorOption c in config.colors) { keys.Add(c.labelKey); Assert.IsNotNull(c.potSprite, c.id); }
            foreach (FontOption f in config.fonts) { keys.Add(f.labelKey); Assert.IsNotNull(f.font, f.id); }
            foreach (CommissionData c in config.commissions)
            {
                keys.AddRange(new[] { c.clientNameKey, c.requestKey, c.idleReactionKey });
                foreach (PictureOption p in c.pictures) keys.Add(p.labelKey);
                foreach (PhraseOption p in c.phrases) keys.Add(p.textKey);
                foreach (InterviewEntry e in c.interviewEntries) if (e.HasClue) keys.Add(e.clueKey);
                foreach (DesignCondition d in c.conditions) { keys.Add(d.goodReactionKey); keys.Add(d.badReactionKey); }
            }
            foreach (string key in keys) Assert.IsTrue(table.Has(key), $"문구 표에 없는 key: {key}");
        }

        [Test]
        public void StringTable_ReadsQuotes_AndFallsBackToKorean()
        {
            var table = new StringTable("key,ko,en_테스트용\na,\"음, 좋아\",\"Say \"\"hi\"\"\"\nb,한국어만,", "en");
            Assert.AreEqual("Say \"hi\"", table.Get("a"));
            Assert.AreEqual("한국어만", table.Get("b"), "번역이 없으면 한국어를 보여야 한다");
        }
    }
}
