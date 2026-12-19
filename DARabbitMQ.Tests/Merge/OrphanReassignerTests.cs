using System;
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
    /// Reassignment of an orphan customization onto another #define (spec 6.8, ATT-002 Q20).
    /// </summary>
    public class OrphanReassignerTests
    {
        private const string Source = @"
#define L2L2_A 100 // goes with L2L2_A_T
#define L2L2_NEW 200 // goes with L2L2_B_T
#define L2L2_C 300
struct L2L2_A_T { int a; };
struct L2L2_B_T { int b; };
struct Other_T { double d; };
";

        private static EventRow Row(AssignmentModel m, string define)
        {
            return m.Events.Single(r => r.DefineName == define);
        }

        private static AssignmentModel MergeWithOrphan(AnalysisResult an, EventCustomization orphan,
            params EventCustomization[] others)
        {
            var cust = new AreaCustomizations();
            cust.Events.Add(orphan);
            cust.Events.AddRange(others);
            return EventAssignmentMerger.Merge(an, cust, null, 8);
        }

        [Fact]
        public void IsReassignable_OnlyForCustomizationsOfRemovedDefines()
        {
            AnalysisResult an = HeaderFixture.Analyze(Source);
            AssignmentModel m = MergeWithOrphan(an, new EventCustomization { Key = "L2L2_OLD", EventName = "Old" },
                new EventCustomization { Key = "L2L2_A", StructName = "Removed_T" });

            Assert.True(OrphanReassigner.IsReassignable(Row(m, "L2L2_OLD"), an));
            // Orphan because its chosen struct is gone, but the #define exists: not reassignable.
            Assert.Equal(EventRowStatus.Orphan, Row(m, "L2L2_A").Status);
            Assert.False(OrphanReassigner.IsReassignable(Row(m, "L2L2_A"), an));
            Assert.False(OrphanReassigner.IsReassignable(Row(m, "L2L2_C"), an));

            Assert.Equal(new[] { "L2L2_A", "L2L2_NEW", "L2L2_C" },
                OrphanReassigner.GetTargets(m.Events, an).Select(r => r.DefineName));
        }

        [Fact]
        public void Reassign_MovesStructNameAndImport_AndDeletesTheOrphan()
        {
            AnalysisResult an = HeaderFixture.Analyze(Source);
            AssignmentModel m = MergeWithOrphan(an, new EventCustomization
            {
                Key = "L2L2_OLD", EventName = "Renamed", StructName = "Other_T", Import = false
            });
            EventRow orphan = Row(m, "L2L2_OLD");
            EventRow target = Row(m, "L2L2_NEW");

            OrphanReassigner.Reassign(m.Events, orphan, target, an, null);

            Assert.True(orphan.IsDeleted);
            Assert.Equal("Other_T", target.StructName);
            Assert.Equal("Renamed", target.EventName);
            Assert.False(target.Import);
            Assert.Equal("200", target.Code);
            Assert.Equal("L2L2_NEW", target.TypeName);
            Assert.Equal(CodeLinkOrigin.Manual, target.Origin);
            Assert.Equal(8, target.SizeByPack[8]);
            Assert.Contains(target.Warnings, w => w.Kind == RowWarningKind.ManualOverridesAuto);

            AreaCustomizations saved = CustomizationExtractor.Extract(m, an, null, null);
            EventCustomization only = Assert.Single(saved.Events);
            Assert.Equal("L2L2_NEW", only.Key);
            Assert.Equal("Other_T", only.StructName);
            Assert.Equal("Renamed", only.EventName);
            Assert.False(only.Import.Value);
        }

        [Fact]
        public void Reassign_StructNone_AndKeepsTheTargetValuesTheOrphanDidNotCustomize()
        {
            AnalysisResult an = HeaderFixture.Analyze(Source);
            AssignmentModel m = MergeWithOrphan(an, new EventCustomization { Key = "L2L2_OLD", StructIsNone = true });
            EventRow target = Row(m, "L2L2_NEW");
            target.EventName = "EditedBefore";

            OrphanReassigner.Reassign(m.Events, Row(m, "L2L2_OLD"), target, an, null);

            Assert.Null(target.StructName);
            Assert.Equal("EditedBefore", target.EventName);
            Assert.True(target.Import);
            Assert.Empty(target.SizeByPack);

            EventCustomization only = Assert.Single(CustomizationExtractor.Extract(m, an, null, null).Events);
            Assert.Equal("L2L2_NEW", only.Key);
            Assert.True(only.StructIsNone);
            Assert.Equal("EditedBefore", only.EventName);
        }

        [Fact]
        public void Reassign_AppliesTheInconsistenciesAgain()
        {
            AnalysisResult an = HeaderFixture.Analyze(Source);
            // The orphan's name collides with the name of another imported event.
            AssignmentModel m = MergeWithOrphan(an, new EventCustomization { Key = "L2L2_OLD", EventName = "L2L2_A" });
            Assert.Empty(InconsistencyDetector.Detect(m.Events));

            OrphanReassigner.Reassign(m.Events, Row(m, "L2L2_OLD"), Row(m, "L2L2_NEW"), an, null);

            Assert.Contains(Row(m, "L2L2_NEW").Inconsistencies, i => i.Kind == InconsistencyKind.DuplicateName);
            Assert.Contains(Row(m, "L2L2_A").Inconsistencies, i => i.Kind == InconsistencyKind.DuplicateName);
        }

        [Fact]
        public void Reassign_StatusFollowsTheSnapshotOfTheTarget()
        {
            AnalysisResult an = HeaderFixture.Analyze(Source);
            ImportSnapshot snap = GenerationPlanBuilder.Build("A", EventAssignmentMerger.Merge(an, null, null, 8), an,
                new AreaCustomizations()).Snapshot;
            var cust = new AreaCustomizations { Events = { new EventCustomization { Key = "L2L2_OLD", EventName = "X" } } };
            AssignmentModel m = EventAssignmentMerger.Merge(an, cust, snap, 8);

            OrphanReassigner.Reassign(m.Events, Row(m, "L2L2_OLD"), Row(m, "L2L2_NEW"), an, snap);

            Assert.Equal(EventRowStatus.Unchanged, Row(m, "L2L2_NEW").Status);
            Assert.Equal("X", Row(m, "L2L2_NEW").EventName);
        }

        [Fact]
        public void Reassign_RefusesInvalidRows()
        {
            AnalysisResult an = HeaderFixture.Analyze(Source);
            AssignmentModel m = MergeWithOrphan(an, new EventCustomization { Key = "L2L2_OLD", EventName = "Old" });
            EventRow orphan = Row(m, "L2L2_OLD");

            Assert.Throws<ArgumentException>(() =>
                OrphanReassigner.Reassign(m.Events, Row(m, "L2L2_A"), Row(m, "L2L2_NEW"), an, null));
            Assert.Throws<ArgumentException>(() => OrphanReassigner.Reassign(m.Events, orphan, orphan, an, null));
            Assert.False(orphan.IsDeleted);
        }
    }
}
