using System.Collections.Generic;
using System.Linq;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Assignment;
using DARabbitMQ.Common.Definitions.Customizations;
using DARabbitMQ.Common.Definitions.Merge;
using DARabbitMQ.Common.Definitions.Plc;
using DARabbitMQ.Tests.Support;
using Xunit;

namespace DARabbitMQ.Tests.Merge
{
    /// <summary>
    /// Swap and PLC buffer flags (ATT-007): defaults by #define prefix, customizations saved only as differences,
    /// orphan reassignment, manual events.
    /// </summary>
    public class PlcFlagsMergeTests
    {
        private static AnalysisResult An
        {
            get { return PlcFixture.Analysis; }
        }

        private static EventRow Row(AssignmentModel m, string define)
        {
            return m.Events.Single(r => r.DefineName == define);
        }

        [Fact]
        public void Defaults_FollowThePrefixAndTheStruct()
        {
            Assert.True(PlcDefaults.DefaultSwap("L1L2_X"));
            Assert.True(PlcDefaults.DefaultSwap("L2L1_X"));
            Assert.False(PlcDefaults.DefaultSwap("L2L2_X"));
            Assert.False(PlcDefaults.DefaultSwap(null));
            Assert.True(PlcDefaults.DefaultPlcBuffer("L1L2_X", "S_T"));
            Assert.False(PlcDefaults.DefaultPlcBuffer("L1L2_X", null));
            Assert.False(PlcDefaults.DefaultPlcBuffer("L2L1_X", "S_T"));
            Assert.Equal(1, PlcDefaults.BufferCount(null));
            Assert.Equal(1, PlcDefaults.BufferCount(0));
            Assert.Equal(5, PlcDefaults.BufferCount(5));

            AssignmentModel m = EventAssignmentMerger.Merge(An, null, null, 1);
            Assert.True(Row(m, "L1L2_ITEM_MSG").Swap);
            Assert.True(Row(m, "L1L2_ITEM_MSG").PlcBuffer);
            Assert.Equal(3, Row(m, "L1L2_ITEM_MSG").BufferDim);
            Assert.Equal(35, Row(m, "L1L2_ITEM_MSG").SizeByPack[1]);
            Assert.True(Row(m, "L1L2_NOSTRUCT").Swap);
            Assert.False(Row(m, "L1L2_NOSTRUCT").PlcBuffer);
            Assert.True(Row(m, "L2L1_KINDS").Swap);
            Assert.False(Row(m, "L2L1_KINDS").PlcBuffer);
            Assert.False(Row(m, "L2L2_PLAIN").Swap);
            Assert.False(Row(m, "L2L2_PLAIN").PlcBuffer);
            Assert.Empty(CustomizationExtractor.Extract(m, An, null, null).Events);
        }

        [Fact]
        public void Extract_SavesOnlyTheChangedFlags_AndRoundTrips()
        {
            AssignmentModel m = EventAssignmentMerger.Merge(An, null, null, 1);
            Row(m, "L2L2_PLAIN").Swap = true;
            Row(m, "L2L1_KINDS").Swap = false;
            Row(m, "L1L2_ITEM_MSG").PlcBuffer = false;

            AreaCustomizations cust = CustomizationExtractor.Extract(m, An, null, null);
            Assert.Equal(new[] { "L1L2_ITEM_MSG", "L2L1_KINDS", "L2L2_PLAIN" }, cust.Events.Select(c => c.Key).OrderBy(k => k));
            EventCustomization item = cust.Events.Single(c => c.Key == "L1L2_ITEM_MSG");
            Assert.Null(item.Swap);
            Assert.False(item.PlcBuffer.Value);
            Assert.Null(item.StructName);
            Assert.Null(item.Import);
            Assert.False(cust.Events.Single(c => c.Key == "L2L1_KINDS").Swap.Value);
            Assert.Null(cust.Events.Single(c => c.Key == "L2L1_KINDS").PlcBuffer);
            Assert.True(cust.Events.Single(c => c.Key == "L2L2_PLAIN").Swap.Value);

            AssignmentModel again = EventAssignmentMerger.Merge(An, cust, null, 1);
            Assert.True(Row(again, "L2L2_PLAIN").Swap);
            Assert.False(Row(again, "L2L1_KINDS").Swap);
            Assert.False(Row(again, "L1L2_ITEM_MSG").PlcBuffer);
            Assert.True(Row(again, "L1L2_ITEM_MSG").Swap);
            Assert.Equal(7, Row(again, "L1L2_ITEM_MSG").SizeByPack[1]);
            Assert.Equal(cust.Events.Count, CustomizationExtractor.Extract(again, An, null, null).Events.Count);
        }

        [Fact]
        public void StructAssignedByHand_PlcBufferFollowsTheDefault()
        {
            // As the popup does: the flag the user did not touch follows the default of the new struct
            AssignmentModel m = EventAssignmentMerger.Merge(An, null, null, 1);
            EventRow row = Row(m, "L1L2_NOSTRUCT");
            row.StructName = "L1L2_OneMsg_T";
            row.PlcBuffer = PlcDefaults.DefaultPlcBuffer(row.DefineName, row.StructName);

            EventCustomization custom = CustomizationExtractor.Extract(m, An, null, null).Events.Single();
            Assert.Equal("L1L2_OneMsg_T", custom.StructName);
            Assert.Null(custom.PlcBuffer);

            var cust = new AreaCustomizations { Events = new List<EventCustomization> { custom } };
            AssignmentModel again = EventAssignmentMerger.Merge(An, cust, null, 1);
            Assert.True(Row(again, "L1L2_NOSTRUCT").PlcBuffer);
            Assert.Equal(24, Row(again, "L1L2_NOSTRUCT").SizeByPack[1]); // no _DIM: one item

            GenerationPlan plan;
            IList<Inconsistency> inconsistencies;
            Assert.True(GenerationPlanBuilder.TryBuild("A", again, An, cust, out plan, out inconsistencies));
            PlannedEvent ev = plan.Events.Single(e => e.DefineName == "L1L2_NOSTRUCT");
            Assert.True(ev.PlcBuffer);
            Assert.True(ev.Swap);
            Assert.Equal(1, ev.BufferCount);
            Assert.False(plan.Events.Single(e => e.DefineName == "L2L2_PLAIN").Swap);
        }

        [Fact]
        public void PlanWithoutStruct_HasNoEnvelope()
        {
            var cust = new AreaCustomizations();
            cust.Events.Add(new EventCustomization { Key = "L1L2_ITEM_MSG", StructIsNone = true, PlcBuffer = true });
            AssignmentModel m = EventAssignmentMerger.Merge(An, cust, null, 1);
            Assert.True(Row(m, "L1L2_ITEM_MSG").PlcBuffer);
            Assert.Empty(Row(m, "L1L2_ITEM_MSG").SizeByPack);

            GenerationPlan plan;
            IList<Inconsistency> inconsistencies;
            Assert.True(GenerationPlanBuilder.TryBuild("A", m, An, cust, out plan, out inconsistencies));
            Assert.False(plan.Events.Single(e => e.DefineName == "L1L2_ITEM_MSG").PlcBuffer);
        }

        [Fact]
        public void OrphanReassignment_MovesTheFlags()
        {
            var cust = new AreaCustomizations();
            cust.Events.Add(new EventCustomization { Key = "L1L2_OLD_MSG", Swap = false, PlcBuffer = false });
            AssignmentModel m = EventAssignmentMerger.Merge(An, cust, null, 1);
            EventRow orphan = Row(m, "L1L2_OLD_MSG");
            Assert.False(orphan.Swap);
            Assert.False(orphan.PlcBuffer);
            EventRow target = Row(m, "L1L2_ITEM_MSG");

            OrphanReassigner.Reassign(m.Events, orphan, target, An, null);
            Assert.False(target.Swap);
            Assert.False(target.PlcBuffer);
            Assert.Equal(7, target.SizeByPack[1]);
            Assert.Equal(3, target.BufferDim);

            EventCustomization saved = CustomizationExtractor.Extract(m, An, null, null).Events.Single();
            Assert.Equal("L1L2_ITEM_MSG", saved.Key);
            Assert.False(saved.Swap.Value);
            Assert.False(saved.PlcBuffer.Value);
        }

        [Fact]
        public void ManualEvents_KeepTheirFlags()
        {
            var cust = new AreaCustomizations();
            cust.Events.Add(new EventCustomization { Key = "L1L2_ItemMsg_T_900", IsManual = true, Code = "900", StructName = "L1L2_ItemMsg_T", EventName = "Manual", Import = true, Swap = true, PlcBuffer = true });
            cust.Events.Add(new EventCustomization { Key = "L2L2_Plain_T_901", IsManual = true, Code = "901", StructName = "L2L2_Plain_T", EventName = "Manual2", Import = true });
            AssignmentModel m = EventAssignmentMerger.Merge(An, cust, null, 1);
            EventRow first = m.Events.Single(r => r.IsManual && r.Code == "900");
            Assert.True(first.Swap);
            Assert.True(first.PlcBuffer);
            Assert.Equal(21, first.SizeByPack[1]); // one item
            EventRow second = m.Events.Single(r => r.IsManual && r.Code == "901");
            Assert.False(second.Swap);
            Assert.False(second.PlcBuffer);

            AreaCustomizations saved = CustomizationExtractor.Extract(m, An, null, null);
            EventCustomization s1 = saved.Events.Single(c => c.Code == "900");
            Assert.True(s1.Swap.Value);
            Assert.True(s1.PlcBuffer.Value);
            Assert.False(saved.Events.Single(c => c.Code == "901").Swap.Value);
        }
    }
}
