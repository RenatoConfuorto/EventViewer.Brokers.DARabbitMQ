using System.Collections.Generic;
using System.Linq;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Assignment;
using DARabbitMQ.Common.Definitions.Customizations;
using DARabbitMQ.Common.Definitions.Merge;
using DARabbitMQ.Tests.Support;
using Xunit;

namespace DARabbitMQ.Tests.Merge
{
    /// <summary>
    /// Merge of analysis, customizations and snapshot (spec 6.7, 6.8), extraction of the customizations, plan.
    /// </summary>
    public class EventAssignmentMergerTests
    {
        private const string Base = @"
#define L2L2_A 100 // goes with L2L2_A_T
#define L2L2_B 200 // goes with L2L2_B_T
#define L2L2_C 300
struct L2L2_A_T { int a; };
struct L2L2_B_T { int b; struct Inner_T in; };
struct Inner_T { short s; };
struct Free_T { int f; };
struct Other_T { double d; };
";

        private static AnalysisResult Analyze(string source = Base)
        {
            return HeaderFixture.Analyze(source);
        }

        private static ImportSnapshot SnapshotOf(AnalysisResult analysis, AreaCustomizations cust)
        {
            AssignmentModel model = EventAssignmentMerger.Merge(analysis, cust, null, 8);
            return GenerationPlanBuilder.Build("A", model, analysis, cust).Snapshot;
        }

        private static EventRow Row(AssignmentModel m, string define)
        {
            return m.Events.Single(r => r.DefineName == define);
        }

        [Fact]
        public void FirstImport_AllNew_ValuesAreAutomatic()
        {
            AnalysisResult an = Analyze();
            AssignmentModel m = EventAssignmentMerger.Merge(an, null, null, 8);
            Assert.Equal(new[] { "L2L2_A", "L2L2_B", "L2L2_C" }, m.Events.Select(r => r.DefineName));
            Assert.All(m.Events, r => Assert.Equal(EventRowStatus.New, r.Status));
            Assert.All(m.Events, r => Assert.True(r.Import));
            EventRow a = Row(m, "L2L2_A");
            Assert.Equal("100", a.Code);
            Assert.Equal("L2L2_A_T", a.StructName);
            Assert.Equal("L2L2_A", a.EventName);
            Assert.Equal("L2L2_A", a.TypeName);
            Assert.Equal(CodeLinkOrigin.Comment, a.Origin);
            Assert.Equal(4, a.SizeByPack[8]);
            Assert.Null(Row(m, "L2L2_C").StructName);
            Assert.Equal(CodeLinkOrigin.None, Row(m, "L2L2_C").Origin);
        }

        [Fact]
        public void SameSources_AreUnchanged()
        {
            AnalysisResult an = Analyze();
            ImportSnapshot snap = SnapshotOf(an, new AreaCustomizations());
            AssignmentModel m = EventAssignmentMerger.Merge(Analyze(), new AreaCustomizations(), snap, 8);
            Assert.All(m.Events, r => Assert.Equal(EventRowStatus.Unchanged, r.Status));
            Assert.All(m.Events, r => Assert.Empty(r.Warnings));
            Assert.All(m.UnassignedStructs, s => Assert.False(s.IsNew));
        }

        [Fact]
        public void ChangedCodeAutoStructOrFields_AreModified()
        {
            ImportSnapshot snap = SnapshotOf(Analyze(), new AreaCustomizations());
            string changed = Base.Replace("L2L2_A 100", "L2L2_A 101")
                .Replace("struct L2L2_B_T { int b;", "struct L2L2_B_T { int b; int extra;")
                .Replace("#define L2L2_C 300", "#define L2L2_C 300 // goes with Other_T");
            AssignmentModel m = EventAssignmentMerger.Merge(Analyze(changed), new AreaCustomizations(), snap, 8);
            Assert.Equal(EventRowStatus.Modified, Row(m, "L2L2_A").Status);
            Assert.Empty(Row(m, "L2L2_A").Warnings);
            Assert.Equal(EventRowStatus.Modified, Row(m, "L2L2_B").Status);
            Assert.Contains(Row(m, "L2L2_B").Warnings, w => w.Kind == RowWarningKind.FingerprintChanged);
            Assert.Equal(EventRowStatus.Modified, Row(m, "L2L2_C").Status);
            Assert.Contains(Row(m, "L2L2_C").Warnings, w => w.Kind == RowWarningKind.AutoChanged);
        }

        [Fact]
        public void ManualStructChoice_OverridesAutoWithWarning()
        {
            var cust = new AreaCustomizations { Events = { new EventCustomization { Key = "L2L2_A", StructName = "Other_T" } } };
            EventRow a = Row(EventAssignmentMerger.Merge(Analyze(), cust, null, 8), "L2L2_A");
            Assert.Equal("Other_T", a.StructName);
            Assert.Equal(CodeLinkOrigin.Manual, a.Origin);
            Assert.Contains(a.Warnings, w => w.Kind == RowWarningKind.ManualOverridesAuto);
        }

        [Fact]
        public void Orphans_CustomizationOfARemovedDefine_AndMissingStruct()
        {
            var cust = new AreaCustomizations
            {
                Events =
                {
                    new EventCustomization { Key = "L2L2_GONE", EventName = "Gone", StructName = "L2L2_A_T" },
                    new EventCustomization { Key = "L2L2_B", StructName = "Removed_T" }
                }
            };
            AnalysisResult an = Analyze();
            AssignmentModel m = EventAssignmentMerger.Merge(an, cust, null, 8);
            EventRow gone = Row(m, "L2L2_GONE");
            Assert.Equal(EventRowStatus.Orphan, gone.Status);
            Assert.False(gone.Import);
            Assert.Equal("Gone", gone.EventName);
            Assert.Equal(EventRowStatus.Orphan, Row(m, "L2L2_B").Status);

            // The orphan customization is preserved until the row is deleted, and is not generated.
            AreaCustomizations kept = CustomizationExtractor.Extract(m, an, null, null);
            Assert.Contains(kept.Events, c => c.Key == "L2L2_GONE" && c.EventName == "Gone" && c.StructName == "L2L2_A_T");
            GenerationPlan plan = GenerationPlanBuilder.Build("A", m, an, kept);
            Assert.DoesNotContain(plan.Events, e => e.DefineName == "L2L2_GONE");
            Assert.Null(plan.Events.Single(e => e.DefineName == "L2L2_B").StructName);

            gone.IsDeleted = true;
            Assert.DoesNotContain(CustomizationExtractor.Extract(m, an, null, null).Events, c => c.Key == "L2L2_GONE");
        }

        [Fact]
        public void SameCode_IsACodeConflictThatBlocksThePlan()
        {
            AnalysisResult an = Analyze(Base.Replace("L2L2_B 200", "L2L2_B 100"));
            AssignmentModel m = EventAssignmentMerger.Merge(an, null, null, 8);
            Assert.Equal(EventRowStatus.CodeConflict, Row(m, "L2L2_A").Status);
            Assert.Equal(EventRowStatus.CodeConflict, Row(m, "L2L2_B").Status);
            GenerationPlan plan;
            IList<Inconsistency> inc;
            Assert.False(GenerationPlanBuilder.TryBuild("A", m, an, null, out plan, out inc));
            Assert.Contains(inc, i => i.Kind == InconsistencyKind.DuplicateCode && i.RelatedKeys.SequenceEqual(new[] { "L2L2_A", "L2L2_B" }));

            Row(m, "L2L2_B").Import = false;
            InconsistencyDetector.Apply(m.Events);
            Assert.Equal(EventRowStatus.New, Row(m, "L2L2_A").Status);
            Assert.True(GenerationPlanBuilder.TryBuild("A", m, an, null, out plan, out inc));
        }

        [Fact]
        public void DuplicateEventName_IgnoresCase()
        {
            AnalysisResult an = Analyze();
            AssignmentModel m = EventAssignmentMerger.Merge(an, null, null, 8);
            Row(m, "L2L2_B").EventName = "l2l2_a";
            IList<Inconsistency> inc = InconsistencyDetector.Detect(m.Events);
            Assert.Contains(inc, i => i.Kind == InconsistencyKind.DuplicateName);
            Row(m, "L2L2_B").Import = false;
            Assert.Empty(InconsistencyDetector.Detect(m.Events));
        }

        [Fact]
        public void ManualEvents_MissingCodeOrName_AreInconsistencies()
        {
            var cust = new AreaCustomizations
            {
                Events =
                {
                    new EventCustomization { Key = "x1", IsManual = true, Code = null, StructName = "Free_T", EventName = "NoCode" },
                    new EventCustomization { Key = "x2", IsManual = true, Code = "555", StructName = "Free_T", EventName = " " },
                    new EventCustomization { Key = "x3", IsManual = true, Code = "abc", StructIsNone = true, EventName = "BadCode" }
                }
            };
            AnalysisResult an = Analyze();
            AssignmentModel m = EventAssignmentMerger.Merge(an, cust, null, 8);
            Assert.Equal(3, m.Events.Count(r => r.IsManual));
            EventRow good = m.Events.Single(r => r.IsManual && r.Code == "555");
            Assert.Equal("Free_T_555", good.TypeName);
            Assert.Equal("Event_abc", m.Events.Single(r => r.IsManual && r.Code == "abc").TypeName);
            IList<Inconsistency> inc = InconsistencyDetector.Detect(m.Events);
            Assert.Equal(2, inc.Count(i => i.Kind == InconsistencyKind.ManualMissingCode));
            Assert.Single(inc, i => i.Kind == InconsistencyKind.ManualMissingName);
            Assert.DoesNotContain(m.UnassignedStructs, s => s.StructName == "Free_T");
        }

        [Fact]
        public void Rename_KeepsTheTypeName()
        {
            AnalysisResult an = Analyze();
            AssignmentModel m = EventAssignmentMerger.Merge(an, null, null, 8);
            Row(m, "L2L2_A").EventName = "Renamed event";
            AreaCustomizations cust = CustomizationExtractor.Extract(m, an, null, null);
            AssignmentModel again = EventAssignmentMerger.Merge(an, cust, null, 8);
            EventRow a = Row(again, "L2L2_A");
            Assert.Equal("Renamed event", a.EventName);
            Assert.Equal("L2L2_A", a.TypeName);
            PlannedEvent planned = GenerationPlanBuilder.Build("A", again, an, cust).Events.Single(e => e.DefineName == "L2L2_A");
            Assert.Equal("L2L2_A", planned.TypeName);
            Assert.Equal("Renamed event", planned.EventName);
        }

        [Fact]
        public void Extract_StoresOnlyTheDifferences_AndRoundTrips()
        {
            AnalysisResult an = Analyze();
            AssignmentModel m = EventAssignmentMerger.Merge(an, null, null, 8);
            Assert.Empty(CustomizationExtractor.Extract(m, an, null, null).Events);

            Row(m, "L2L2_A").StructName = null;
            Row(m, "L2L2_B").Import = false;
            Row(m, "L2L2_C").StructName = "Other_T";
            m.Events.Add(new EventRow { IsManual = true, Code = "0777", StructName = "Free_T", EventName = " Manual ", Import = true });
            AreaCustomizations cust = CustomizationExtractor.Extract(m, an, null, null);
            Assert.Equal(4, cust.Events.Count);
            EventCustomization a = cust.Events.Single(c => c.Key == "L2L2_A");
            Assert.True(a.StructIsNone);
            Assert.Null(a.EventName);
            Assert.Null(a.Import);
            EventCustomization b = cust.Events.Single(c => c.Key == "L2L2_B");
            Assert.False(b.Import.Value);
            Assert.Null(b.StructName);
            Assert.Equal("Other_T", cust.Events.Single(c => c.Key == "L2L2_C").StructName);
            EventCustomization manual = cust.Events.Single(c => c.IsManual);
            Assert.Equal("Free_T_777", manual.Key);
            Assert.Equal("777", manual.Code);
            Assert.Equal("Manual", manual.EventName);

            AssignmentModel again = EventAssignmentMerger.Merge(an, cust, null, 8);
            Assert.Null(Row(again, "L2L2_A").StructName);
            Assert.False(Row(again, "L2L2_B").Import);
            Assert.Equal("Other_T", Row(again, "L2L2_C").StructName);
            EventRow manualRow = again.Events.Single(r => r.IsManual);
            Assert.Equal("777", manualRow.Code);
            Assert.Equal("Free_T", manualRow.StructName);
            AreaCustomizations second = CustomizationExtractor.Extract(again, an, null, null);
            Assert.Equal(cust.Events.Select(c => c.Key + c.StructName + c.StructIsNone + c.EventName + c.Import + c.Code),
                second.Events.Select(c => c.Key + c.StructName + c.StructIsNone + c.EventName + c.Import + c.Code));
        }

        [Fact]
        public void UnassignedStructs_ExcludeUsedAndNested_AndKeepIgnored()
        {
            AnalysisResult an = Analyze();
            var cust = new AreaCustomizations { IgnoredStructs = { "Free_T" } };
            AssignmentModel m = EventAssignmentMerger.Merge(an, cust, null, 8);
            Assert.Equal(new[] { "Free_T", "Other_T" }, m.UnassignedStructs.Select(s => s.StructName).OrderBy(n => n));
            Assert.True(m.UnassignedStructs.Single(s => s.StructName == "Free_T").Ignored);
            Assert.False(m.UnassignedStructs.Single(s => s.StructName == "Other_T").Ignored);
            Assert.All(m.UnassignedStructs, s => Assert.True(s.IsNew));

            // Assigning an ignored struct drops it from the ignored list.
            Row(m, "L2L2_C").StructName = "Free_T";
            m.UnassignedStructs.Single(s => s.StructName == "Other_T").Ignored = true;
            AreaCustomizations extracted = CustomizationExtractor.Extract(m, an, null, null);
            Assert.Equal(new[] { "Other_T" }, extracted.IgnoredStructs);
        }
    }
}
