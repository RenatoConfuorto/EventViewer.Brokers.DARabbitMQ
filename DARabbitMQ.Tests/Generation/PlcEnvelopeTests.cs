using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using DARabbitMQ.Common.Definitions.Analysis;
using DARabbitMQ.Common.Definitions.Assignment;
using DARabbitMQ.Common.Definitions.Customizations;
using DARabbitMQ.Common.Definitions.Plc;
using DARabbitMQ.Tests.Support;
using EventViewer.Contract.Helpers;
using EventViewer.MessagesDef;
using Library_DARabbitMQ.Protocol;
using Xunit;

namespace DARabbitMQ.Tests.Generation
{
    /// <summary>
    /// L1L2 PLC buffer envelope (ATT-007): N from the _DIM #define, layout for every Pack, generated type, and the
    /// SWAP_&lt;A&gt; map read by the catalog.
    /// </summary>
    public class PlcEnvelopeTests
    {
        private static readonly string[] EnvelopeProperties =
        {
            "ChangeCounter", "BufferPointer", "BufferMaxElem", "Spare1", "Spare2", "Spare3", "Items", "ChangeCounterBottom"
        };

        [Fact]
        public void Analysis_ExposesTheDimOfTheEvent_AndKeepsDimOutOfTheEvents()
        {
            AnalysisResult an = PlcFixture.Analysis;
            Assert.Equal(3, an.Events.Single(e => e.DefineName == "L1L2_ITEM_MSG").BufferDim);
            Assert.Null(an.Events.Single(e => e.DefineName == "L1L2_ONE_MSG").BufferDim);
            Assert.DoesNotContain(an.Events, e => e.DefineName.EndsWith("_DIM"));
        }

        [Fact]
        public void SampleDim_L1L2IdentifMsg_IsFive()
        {
            Assert.Equal(5, SampleAnalysis.WithManualDefinitions.Events.Single(e => e.DefineName == "L1L2_IDENTIF_MSG").BufferDim);
        }

        [Theory]
        [InlineData("L1L2_ItemMsg_T", 3, 1, 12 + 3 * 7 + 2)]
        [InlineData("L1L2_ItemMsg_T", 3, 2, 38)]      // body 8 (aligned to 2): 12 + 24 + 2
        [InlineData("L1L2_ItemMsg_T", 3, 8, 40)]      // body 8, align 4: 12 + 24 + 2 -> 40
        [InlineData("L1L2_OneMsg_T", 1, 1, 12 + 10 + 2)]
        [InlineData("L1L2_OneMsg_T", 1, 8, 40)]       // items at 16 (double), 16 bytes, trailer at 32, size 40
        public void Layout_FollowsThePack(string body, int count, int pack, int expected)
        {
            StructDefinition envelope = PlcEnvelope.Build("ENV", PlcFixture.Analysis.Struct(body), count);
            Assert.Equal(expected, envelope.SizeByPack[pack]);
            Assert.Equal(new[] { 0, 2, 4, 6, 8, 10 }, envelope.Fields.Take(6).Select(f => f.OffsetByPack[pack]));
        }

        [Fact]
        public void EventSize_IsTheEnvelopeOnlyWithTheFlag()
        {
            StructDefinition body = PlcFixture.Analysis.Struct("L1L2_ItemMsg_T");
            Assert.Equal(7, PlcEnvelope.EventSizeByPack(body, false, 3)[1]);
            Assert.Equal(35, PlcEnvelope.EventSizeByPack(body, true, 3)[1]);
            Assert.Equal(21, PlcEnvelope.EventSizeByPack(body, true, null)[1]); // no _DIM: one item
            Assert.Empty(PlcEnvelope.EventSizeByPack(null, true, 3));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(8)]
        public void GeneratedEnvelope_MatchesTheLayoutAndTheRowSize(int pack)
        {
            GenerationPlan plan;
            AssignmentModel model;
            Assembly asm = PlcFixture.Generate(PlcFixture.Analysis, null, pack, out plan, out model);

            foreach (string define in new[] { "L1L2_ITEM_MSG", "L1L2_ONE_MSG" })
            {
                PlannedEvent ev = plan.Events.Single(e => e.DefineName == define);
                Assert.True(ev.PlcBuffer);
                StructDefinition envelope = PlcEnvelope.Build(define, PlcFixture.Analysis.Struct(ev.StructName), ev.BufferCount);
                Type t = PlcFixture.EventType(asm, define);
                Assert.Equal(EnvelopeProperties, t.GetProperties().Select(p => p.Name));
                Assert.Equal(envelope.SizeByPack[pack], Marshal.SizeOf(t));
                Assert.Equal(envelope.SizeByPack[pack], model.Events.Single(r => r.DefineName == define).SizeByPack[pack]);
                Assert.Equal(pack, t.StructLayoutAttribute.Pack);

                FieldInfo[] fields = t.GetFields(BindingFlags.Instance | BindingFlags.NonPublic);
                for (int i = 0; i < fields.Length; i++)
                    Assert.Equal(envelope.Fields[i].OffsetByPack[pack], (int)Marshal.OffsetOf(t, fields[i].Name));

                PropertyInfo items = t.GetProperty("Items");
                Assert.True(items.PropertyType.IsArray);
                Assert.Equal(ev.StructName, items.PropertyType.GetElementType().Name);
                Assert.Equal(ev.BufferCount, Utils.GetArrayPropertyLength(items));
                Assert.Equal(typeof(ushort), t.GetProperty("ChangeCounterBottom").PropertyType);
            }
            Assert.Equal(3, plan.Events.Single(e => e.DefineName == "L1L2_ITEM_MSG").BufferCount);
            Assert.Equal(1, plan.Events.Single(e => e.DefineName == "L1L2_ONE_MSG").BufferCount);

            // L2L1 / L2L2: the struct itself
            Assert.Equal(PlcFixture.Analysis.Struct("L2L1_Kinds_T").SizeByPack[pack], Marshal.SizeOf(PlcFixture.EventType(asm, "L2L1_KINDS")));
            Assert.Equal(4, Marshal.SizeOf(PlcFixture.EventType(asm, "L2L2_PLAIN")));
        }

        [Fact]
        public void PlcBufferOff_GeneratesTheStruct()
        {
            var cust = new AreaCustomizations();
            cust.Events.Add(new EventCustomization { Key = "L1L2_ITEM_MSG", PlcBuffer = false });
            GenerationPlan plan;
            AssignmentModel model;
            Assembly asm = PlcFixture.Generate(PlcFixture.Analysis, cust, 1, out plan, out model);
            Assert.False(plan.Events.Single(e => e.DefineName == "L1L2_ITEM_MSG").PlcBuffer);
            Type t = PlcFixture.EventType(asm, "L1L2_ITEM_MSG");
            Assert.Equal(7, Marshal.SizeOf(t));
            Assert.Equal(new[] { "A", "S" }, t.GetProperties().Select(p => p.Name));
        }

        [Fact]
        public void SwapMap_IsGenerated_AndReadByTheCatalog()
        {
            GenerationPlan plan;
            AssignmentModel model;
            Assembly asm = PlcFixture.Generate(PlcFixture.Analysis, null, 1, out plan, out model);
            Type comDefs = PlcFixture.ComDefs(asm);
            string suffix = comDefs.Name.Substring("ComDefs_".Length);
            var swap = (HashSet<string>)comDefs.GetField("SWAP_" + suffix).GetValue(null);
            // Events without struct are listed too (they arrive as RawMessage, unchanged)
            Assert.Equal(new[] { "1100", "1101", "1102", "1500" }, swap.OrderBy(c => c));

            DefinitionCatalog catalog = DefinitionCatalog.Build(new[] { asm });
            Assert.Equal(4, catalog.SwapCount);
            Assert.True(catalog.IsSwapped("1500"));
            Assert.False(catalog.IsSwapped("2000"));
            Assert.False(catalog.IsSwapped(null));
        }

        [Fact]
        public void Catalog_WithoutSwapField_SwapsNothing()
        {
            DefinitionCatalog catalog = DefinitionCatalog.Build(new[] { typeof(ComDefs_TEST).Assembly });
            Assert.Equal(0, catalog.SwapCount);
            Assert.False(catalog.IsSwapped("1234"));
        }
    }
}
