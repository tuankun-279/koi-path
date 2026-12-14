using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using KoiPath.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace KoiPath.Tests
{
    /// <summary>
    /// Golden vectors exported from the frozen HTML5 reference by Reference/tools/export-golden.js.
    /// The vectors are never edited: the port changes until these pass.
    /// </summary>
    public class GoldenTests
    {
        static readonly Dictionary<string, JObject> Cache = new Dictionary<string, JObject>();

        internal static JObject Load(string name)
        {
            if (Cache.TryGetValue(name, out var o)) return o;
            string path = Path.Combine(Application.dataPath, "KoiPath/Tests/Golden", name);
            // Decimal keeps the exact digits Node wrote; D() then rounds them to the nearest double.
            using (var reader = new JsonTextReader(new StringReader(File.ReadAllText(path))) { FloatParseHandling = FloatParseHandling.Decimal })
                o = JObject.Load(reader);
            Cache[name] = o;
            return o;
        }

        internal static double D(JToken t) => ExactDouble.Parse(((decimal)t).ToString(CultureInfo.InvariantCulture));

        static int[] Ints(JToken t) => t.Select(x => (int)x).ToArray();

        static string KindOf(JToken t) => t == null || t.Type == JTokenType.Null ? null : (string)t;

        internal static void AssertLevel(JToken exp, LevelData lv, string ctx, bool made)
        {
            var fams = (JArray)exp["fams"];
            Assert.AreEqual(fams.Count, lv.Fams.Count, ctx + " fams count");
            for (int i = 0; i < fams.Count; i++)
            {
                Assert.AreEqual((int)fams[i]["dir"], lv.Fams[i].Dir, $"{ctx} fam {i} dir");
                CollectionAssert.AreEqual(Ints(fams[i]["cells"]), lv.Fams[i].Cells, $"{ctx} fam {i} cells");
            }
            CollectionAssert.AreEqual(Ints(exp["mk"]), lv.Mk, ctx + " mk");
            CollectionAssert.AreEqual(Ints(exp["water"]), lv.Water, ctx + " water");
            if (!made) return;
            Assert.AreEqual((int)exp["d"], lv.D, ctx + " d");
            Assert.AreEqual(D(exp["stuck"]), lv.Stuck, ctx + " stuck");
            CollectionAssert.AreEqual(Ints(exp["sol"]), lv.Sol, ctx + " sol");
        }

        static LevelData FromJson(JToken lv)
        {
            var fams = ((JArray)lv["fams"]).Select(f => new Fam((int)f["dir"], Ints(f["cells"]))).ToList();
            return new LevelData(fams, Ints(lv["mk"]), Ints(lv["water"]));
        }

        [Test]
        public void Rng_MatchesReference()
        {
            foreach (var c in Load("rng.json")["cases"])
            {
                var r = new XorShiftRng((long)c["seed"]);
                var values = (JArray)c["values"];
                for (int i = 0; i < values.Count; i++)
                    Assert.AreEqual(D(values[i]), r.Next(), $"seed {c["seed"]} value {i}");
            }
        }

        [Test]
        public void Sort3_MatchesV8()
        {
            foreach (var c in Load("sort3.json")["cases"])
            {
                var r = new XorShiftRng((int)c["seed"]);
                int back = (int)c["back"];
                var dirs = new List<int>();
                for (int d = 0; d < 4; d++) if (d != back) dirs.Add(d);
                V8Sort.Sort(dirs, (a, b) => r.Next() - .5);
                string ctx = $"seed {c["seed"]} back {back}";
                CollectionAssert.AreEqual(Ints(c["result"]), dirs, ctx);
                Assert.AreEqual((int)c["rngCalls"], r.Calls, ctx + " calls");
            }
        }

        [Test]
        public void Recipe_MatchesReference()
        {
            foreach (var c in Load("recipe.json")["cases"])
            {
                var cfg = c["cfg"];
                var r = Recipe.For((int)c["d"], KindOf(c["kind"]));
                string ctx = $"d {c["d"]} kind {c["kind"]}";
                Assert.AreEqual((int)cfg["fams"], r.Fams, ctx);
                Assert.AreEqual((int)cfg["canals"], r.Canals, ctx);
                Assert.AreEqual(cfg["bend"] != null && (bool)cfg["bend"], r.Bend, ctx);
                Assert.AreEqual((int)cfg["mirrors"], r.Mirrors, ctx);
                Assert.AreEqual((int)cfg["lmin"], r.Lmin, ctx);
                Assert.AreEqual((int)cfg["lmax"], r.Lmax, ctx);
                Assert.AreEqual(D(cfg["lo"]), r.Lo, ctx);
                Assert.AreEqual(D(cfg["hi"]), r.Hi, ctx);
                Assert.AreEqual((int)cfg["minW"], r.MinW, ctx);
                Assert.AreEqual((int)cfg["minM"], r.MinM, ctx);
            }
        }

        [Test]
        public void Build_MatchesReference()
        {
            foreach (var c in Load("build.json")["cases"])
            {
                string kind = KindOf(c["kind"]);
                var lv = Generator.Build(Recipe.For((int)c["d"], kind), new XorShiftRng((int)c["rngSeed"]));
                AssertLevel(c["out"], lv, $"build d {c["d"]} kind {kind} seed {c["rngSeed"]}", false);
            }
        }

        static IEnumerable<int> LevelCases() => Enumerable.Range(0, Load("levels.json")["cases"].Count());

        [TestCaseSource(nameof(LevelCases))]
        public void Make_MatchesReference(int index)
        {
            var c = Load("levels.json")["cases"][index];
            var lv = Generator.Make((long)c["seed"], (int)c["d"], KindOf(c["kind"]));
            string ctx = $"case {index} n {c["n"]} day {c["day"]} seed {c["seed"]}";
            if (c["level"] == null || c["level"].Type == JTokenType.Null) { Assert.IsNull(lv, ctx); return; }
            Assert.IsNotNull(lv, ctx);
            AssertLevel(c["level"], lv, ctx, true);
        }

        static void AssertSolve(JToken exp, SolveResult got, string ctx)
        {
            Assert.AreEqual((bool)exp["loop"], got.Loop, ctx + " loop");
            Assert.AreEqual((bool)exp["out"], got.Out, ctx + " out");
            if (exp["order"] == null || exp["order"].Type == JTokenType.Null) { Assert.IsNull(got.Order, ctx + " order"); return; }
            Assert.IsNotNull(got.Order, ctx + " order");
            var order = (JArray)exp["order"];
            Assert.AreEqual(order.Count, got.Order.Count, ctx + " order length");
            for (int k = 0; k < order.Count; k++)
            {
                Assert.AreEqual((int)order[k]["i"], got.Order[k].I, $"{ctx} step {k} i");
                Assert.AreEqual((bool)order[k]["water"], got.Order[k].Water, $"{ctx} step {k} water");
                Assert.AreEqual((int)order[k]["mir"], got.Order[k].Mir, $"{ctx} step {k} mir");
            }
        }

        static IEnumerable<int> SolveCases() => Enumerable.Range(0, Load("solve.json")["cases"].Count());

        [TestCaseSource(nameof(SolveCases))]
        public void TraceSolveStuckRate_MatchReference(int index)
        {
            var c = Load("solve.json")["cases"][index];
            int refIdx = (int)c["ref"];
            var lv = FromJson(Load("levels.json")["cases"][refIdx]["level"]);
            string ctx = $"solve case {index} (level case {refIdx})";

            var st = BoardState.From(lv);
            var traces = (JArray)c["traces"];
            for (int i = 0; i < traces.Count; i++)
            {
                var exp = traces[i];
                var t = Rules.Trace(lv.Water, (int[])st.Mk.Clone(), st.Occ, lv.Fams[i]);
                string tc = $"{ctx} trace {i}";
                Assert.AreEqual((bool)exp["clear"], t.Clear, tc + " clear");
                CollectionAssert.AreEqual(Ints(exp["cells"]), t.Cells, tc + " cells");
                if (exp["dir"] != null) Assert.AreEqual((int)exp["dir"], t.Dir, tc + " dir");
                Assert.AreEqual(exp["block"] != null ? (int)exp["block"] : -1, t.Block, tc + " block");
                Assert.AreEqual(exp["loop"] != null && (bool)exp["loop"], t.Loop, tc + " loop");
            }

            // the reference rule: own body blocks (the game drops it since 2026-12-14, see Rules.Trace)
            AssertSolve(c["solve"], Solver.Solve(lv, BoardState.From(lv), Solver.HintBudget, ownBodyBlocks: true), ctx);

            var sr = Generator.StuckRate(lv, Generator.StuckRuns, new XorShiftRng((long)c["stuckRateSeed"]));
            Assert.AreEqual(D(c["stuckRate"]["rate"]), sr.Rate, ctx + " stuck rate");
            Assert.AreEqual((bool)c["stuckRate"]["loop"], sr.Loop, ctx + " stuck loop");

            foreach (var a in c["after"])
            {
                var s2 = BoardState.From(lv);
                int first = (int)a["removed"];
                var tr = Rules.Trace(lv.Water, s2.Mk, s2.Occ, lv.Fams[first]);
                Rules.Apply(lv, s2, first, tr);
                CollectionAssert.AreEqual(Ints(a["mk"]), s2.Mk, ctx + " after mk");
                AssertSolve(a["solve"], Solver.Solve(lv, s2, Solver.HintBudget, ownBodyBlocks: true), ctx + " after");
            }
        }

        /// <summary>Tier labels in the reference (Vietnamese source text, compared as data).</summary>
        static readonly string[] RefTiers = { "Dễ", "Vừa", "Khá khó", "Khó", "Rất khó" };

        static string RefTag(LevelTag t) => t == LevelTag.Tutorial ? "hd" : t == LevelTag.Rest ? "rest" : t == LevelTag.Hard ? "hard" : "";

        [Test]
        public void LevelMetaAndAdaptive_MatchReference()
        {
            var g = Load("adaptive.json");
            foreach (var c in g["meta_cases"])
            {
                double r = D(c["r"]);
                int n = (int)c["n"];
                string ctx = $"r {r} n {n}";
                var m = Levels.Meta(n);
                Assert.AreEqual(KindOf(c["meta"]["kind"]), m.Kind, ctx + " kind");
                Assert.AreEqual((int)c["meta"]["off"], m.Off, ctx + " off");
                Assert.AreEqual((string)c["meta"]["tag"], RefTag(m.Tag), ctx + " tag");
                int d = Adaptive.LevelD(m, r);
                Assert.AreEqual((int)c["d"], d, ctx + " d");
                Assert.AreEqual((string)c["tier"], RefTiers[Adaptive.TierIndex(d)], ctx + " tier");
                Assert.AreEqual((int)c["skill10"], Adaptive.Skill10(r), ctx + " skill10");
            }
        }

        [Test]
        public void AdaptiveSessions_MatchReference()
        {
            // the HTML5 reference gives +1 hint for 3 and 5 wins in a row (Remote Config hint_win_row = 1)
            HintRules.Current.WinRow = 1;
            try { AdaptiveSessions(); } finally { HintRules.Current.CopyFrom(new HintRules()); }
        }

        void AdaptiveSessions()
        {
            foreach (var sess in Load("adaptive.json")["sessions"])
            {
                var s = new SaveData();
                int n = 1;
                foreach (var step in sess["steps"])
                {
                    string tok = (string)step["tok"];
                    if (tok == "L") Progression.ApplyMainLoss(s);
                    else { Progression.ApplyMainWin(s, n, tok[1] - '0'); n++; }
                    string ctx = $"{sess["script"]} at {tok} (n {n})";
                    Assert.AreEqual((int)step["n"], n, ctx + " n");
                    Assert.AreEqual(D(step["r"]), s.R, ctx + " r");
                    Assert.AreEqual((int)step["lossRow"], s.LossRow, ctx + " lossRow");
                    Assert.AreEqual((int)step["winRow"], s.WinRow, ctx + " winRow");
                    Assert.AreEqual((int)step["hints"], s.Hints, ctx + " hints");
                    Assert.AreEqual((int)step["lvl"], s.Lvl, ctx + " lvl");
                    Assert.AreEqual((int)step["nests"], s.Nests, ctx + " nests");
                    Assert.AreEqual((int)step["nextD"], Progression.LevelD(s, n), ctx + " nextD");
                    Assert.AreEqual((string)step["tier"], RefTiers[Adaptive.TierIndex(Adaptive.Skill10(s.R))], ctx + " tier");
                }
            }
        }

        [Test]
        public void GroupColours_NeighboursNeverShareAColour()
        {
            foreach (var c in Load("levels.json")["cases"])
            {
                if (c["level"].Type == JTokenType.Null) continue;
                var lv = FromJson(c["level"]);
                var col = GroupColours.Assign(lv.Fams);
                CollectionAssert.AreEqual(col, GroupColours.Assign(lv.Fams), "deterministic");
                var owner = new int[Board.N];
                for (int i = 0; i < owner.Length; i++) owner[i] = -1;
                for (int i = 0; i < lv.Fams.Count; i++) foreach (int cell in lv.Fams[i].Cells) owner[cell] = i;
                for (int i = 0; i < lv.Fams.Count; i++)
                {
                    Assert.That(col[i], Is.InRange(0, GroupColours.PaletteSize - 1));
                    foreach (int cell in lv.Fams[i].Cells)
                        for (int d = 0; d < 4; d++)
                        {
                            int x = Board.X(cell) + Board.DX[d], y = Board.Y(cell) + Board.DY[d];
                            if (!Board.Inside(x, y)) continue;
                            int o = owner[Board.Cell(x, y)];
                            if (o >= 0 && o != i) Assert.AreNotEqual(col[o], col[i], $"seed {c["seed"]}: groups {i} and {o} touch and share a colour");
                        }
                }
            }
        }

        [Test]
        public void EncodedLevel_RoundTrips()
        {
            var c = Load("levels.json")["cases"][10];
            var lv = FromJson(c["level"]);
            lv.D = (int)c["level"]["d"];
            var back = EncodedLevel.Encode(lv).Decode();
            AssertLevel(c["level"], back, "round trip", false);
            Assert.AreEqual(lv.D, back.D);
        }
    }
}
