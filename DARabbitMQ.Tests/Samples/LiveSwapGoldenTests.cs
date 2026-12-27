using System;
using System.IO;
using System.Linq;
using System.Reflection;
using DARabbitMQ.Common.Definitions.Assignment;
using DARabbitMQ.Common.Definitions.Customizations;
using DARabbitMQ.Tests.Support;
using EventViewer.Contract.Models;
using Library_DARabbitMQ.Protocol;
using Library_DARabbitMQ.Transport;
using Xunit;

namespace DARabbitMQ.Tests.Samples
{
    /// <summary>
    /// Golden decode of real payloads captured on the plant domain FPL2_WEACMRT (task 011 live check), Pack 1, with
    /// the definitions generated from the samples and the 1140 body struct assigned by hand (as in the popup):
    /// 1540 L2L1_IDENTIF_DATA (114 bytes) and 1140 L1L2_IDENTIF_MSG (PLC buffer of 5 items, 1154 bytes), both in PLC
    /// byte order (ATT-007).
    /// </summary>
    public class LiveSwapGoldenTests
    {
        private static readonly Lazy<DefinitionCatalog> _catalog = new Lazy<DefinitionCatalog>(() =>
        {
            var cust = new AreaCustomizations();
            cust.Events.Add(new EventCustomization { Key = "L1L2_IDENTIF_MSG", StructName = "L1L2_IdentifMessage_T" });
            GenerationPlan plan;
            AssignmentModel model;
            Assembly asm = PlcFixture.Generate(SampleAnalysis.WithManualDefinitions, cust, 1, out plan, out model);
            return DefinitionCatalog.Build(new[] { asm });
        });

        private static byte[] Payload(string file)
        {
            return HexConverter.FromHex(File.ReadAllText(Path.Combine(SampleAnalysis.SamplesDirectory, "Live", file)));
        }

        private static object Decode(string code, byte[] payload)
        {
            using (new LogCapture())
            {
                MessageBuffer b = new MessageBufferFactory(new PayloadCodec()).Create(
                    new TransportMessage { Code = code, Group = "EVNSERVER", Payload = payload }, _catalog.Value);
                Assert.IsNotType<RawMessage>(b.Message);
                return b.Message;
            }
        }

        private static object Get(object value, string path)
        {
            return PlcFixture.Get(value, path);
        }

        [Fact]
        public void Real1540_L2L1IdentifData()
        {
            byte[] payload = Payload("1540_L2L1_IDENTIF_DATA.hex");
            Assert.Equal(114, payload.Length);
            Assert.True(_catalog.Value.IsSwapped("1540"));
            object m = Decode("1540", payload);

            Assert.Equal((ushort)30258, Get(m, "Spare")); // 16-bit: native order
            Assert.Equal(30258, Get(m, "Data.IN_COIL_NO"));
            Assert.Equal("TESTCOIL0258", Get(m, "Data.IN_COIL_ID"));
            Assert.Equal("MAT30258", Get(m, "Data.MATERIAL_GRADE_ID"));
            Assert.Equal(1270f, Get(m, "Data.WIDTH"));
            Assert.Equal(2.08f, Get(m, "Data.THICKNESS"));
            Assert.Equal(1900f, Get(m, "Data.EXT_DIAMETER"));
            Assert.Equal(610f, Get(m, "Data.INT_DIAMETER"));
            Assert.Equal(40239f, Get(m, "Data.WEIGHT"));
            Assert.Equal(1.08f, Get(m, "Data.TARGET_THICKNESS"));

            // Send: encode then swap gives back the received bytes
            Assert.Equal(payload, new PayloadCodec().Encode(m, true));
        }

        [Fact]
        public void Real1140_L1L2IdentifMsg_PlcBufferOfFiveItems()
        {
            byte[] payload = Payload("1140_L1L2_IDENTIF_MSG.hex");
            Assert.Equal(1154, payload.Length);
            Assert.True(_catalog.Value.IsSwapped("1140"));
            object m = Decode("1140", payload);

            Assert.Equal("L1L2_IDENTIF_MSG", m.GetType().Name);
            Assert.Equal((ushort)30258, Get(m, "ChangeCounter"));
            Assert.Equal((ushort)4, Get(m, "BufferPointer"));
            Assert.Equal((ushort)5, Get(m, "BufferMaxElem"));
            Assert.Equal((ushort)64215, Get(m, "Spare1"));
            Assert.Equal((ushort)1, Get(m, "Spare2"));
            Assert.Equal((ushort)30258, Get(m, "ChangeCounterBottom"));

            var items = (Array)Get(m, "Items");
            Assert.Equal(5, items.Length);
            // BufferPointer is 1-based: item 4 is at index 3
            for (int i = 0; i < 5; i++)
                Assert.Equal(i == 3 ? 30258 : 0, Get(m, "Items[" + i + "].COIL_NO"));
            Assert.Equal("TESTCOIL0258", ((string)Get(m, "Items[3].COIL_ID")).TrimEnd());
            Assert.Equal("MAT30258", ((string)Get(m, "Items[3].MATERIAL_NUM")).TrimEnd());
            Assert.Equal("K32", ((string)Get(m, "Items[3].ALLOY_CODE")).TrimEnd());
            Assert.Equal(2.08f, Get(m, "Items[3].THICKNESS"));
            Assert.Equal(1270f, Get(m, "Items[3].WIDTH"));
            Assert.Equal(1900f, Get(m, "Items[3].EXT_DIAMETER"));
            Assert.Equal(40239f, Get(m, "Items[3].WEIGHT"));
            Assert.Equal(1.08f, Get(m, "Items[3].TARGET_THICKNESS"));
            Assert.Equal(1.18, (float)Get(m, "Items[3].TARGET_THICKNESS_PTOL"), 5);
        }

        [Fact]
        public void Real1140_WithoutTheBodyStruct_IsARawMessageWithTheOriginalBytes()
        {
            byte[] payload = Payload("1140_L1L2_IDENTIF_MSG.hex");
            GenerationPlan plan;
            AssignmentModel model;
            DefinitionCatalog catalog = DefinitionCatalog.Build(new[] { PlcFixture.Generate(SampleAnalysis.WithManualDefinitions, null, 1, out plan, out model) });
            Assert.True(catalog.IsSwapped("1140"));
            using (new LogCapture())
            {
                MessageBuffer b = new MessageBufferFactory(new PayloadCodec()).Create(new TransportMessage { Code = "1140", Payload = payload }, catalog);
                RawMessage raw = Assert.IsType<RawMessage>(b.Message);
                Assert.Equal(RawMessageReason.EventWithoutStruct, raw.Reason);
                Assert.Equal(payload, raw.GetPayloadBytes());
            }
        }
    }
}
