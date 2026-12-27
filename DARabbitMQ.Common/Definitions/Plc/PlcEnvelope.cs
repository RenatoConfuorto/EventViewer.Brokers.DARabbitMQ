using System;
using System.Collections.Generic;

using DARabbitMQ.Common.Definitions.Analysis;

namespace DARabbitMQ.Common.Definitions.Plc
{
    /// <summary>
    /// Layout of the L1L2 PLC buffer (ATT-007), as built by the DA function TRK_build_buffer:
    /// <code>
    /// WORD ChangeCounter, BufferPointer, BufferMaxElem, Spare1, Spare2, Spare3;   // header (HEADER_DIM = 6)
    /// Body Items[N];                                                              // N = &lt;DEFINE&gt;_DIM, else 1
    /// WORD ChangeCounterBottom;                                                   // trailer
    /// </code>
    /// The sender header words are {ChangeCounter, BufferPointer, BufferMaxElem, servicecode, opcode, opdata}: the
    /// last three are named Spare1..3 as in the L2L1 structs. Size = 12 + N·size + 2 at Pack 1; for the other Packs
    /// the MSVC rules of the analyzer apply (member alignment = min(natural, pack)). Header and trailer are 16-bit,
    /// so the PLC swap leaves them unchanged.
    /// </summary>
    public static class PlcEnvelope
    {
        public const string CHANGE_COUNTER = "ChangeCounter";
        public const string BUFFER_POINTER = "BufferPointer";
        public const string BUFFER_MAX_ELEM = "BufferMaxElem";
        public const string SPARE1 = "Spare1";
        public const string SPARE2 = "Spare2";
        public const string SPARE3 = "Spare3";
        public const string ITEMS = "Items";
        public const string CHANGE_COUNTER_BOTTOM = "ChangeCounterBottom";

        /// <summary>
        /// Words of the header.
        /// </summary>
        public const int HEADER_WORDS = 6;

        private static readonly int[] Packs = { 1, 2, 4, 8, 16 };

        /// <summary>
        /// Synthetic struct of the envelope of <paramref name="body"/> with <paramref name="count"/> items, laid out
        /// for every Pack (the body must be laid out). Its name is <paramref name="name"/>.
        /// </summary>
        public static StructDefinition Build(string name, StructDefinition body, int count)
        {
            if (body == null)
                throw new ArgumentNullException(nameof(body));
            if (count <= 0)
                throw new ArgumentOutOfRangeException(nameof(count), "The PLC buffer needs at least one item.");

            var envelope = new StructDefinition
            {
                Name = name,
                File = body.File,
                Line = body.Line,
                IsComplete = body.IsComplete,
                IsUnsupported = body.IsUnsupported,
                Problem = body.Problem,
                Fingerprint = body.Fingerprint
            };
            envelope.Fields.Add(Word(CHANGE_COUNTER, "Change counter"));
            envelope.Fields.Add(Word(BUFFER_POINTER, "Position of the last item written (1-based)"));
            envelope.Fields.Add(Word(BUFFER_MAX_ELEM, "Number of items of the buffer"));
            envelope.Fields.Add(Word(SPARE1, "Service code"));
            envelope.Fields.Add(Word(SPARE2, "Operation code"));
            envelope.Fields.Add(Word(SPARE3, "Operation data"));
            var items = new StructFieldDefinition
            {
                Name = ITEMS,
                Kind = FieldPrimitiveKind.Struct,
                TypeName = body.Name,
                NestedStructName = body.Name,
                Comment = "Items of the PLC buffer"
            };
            items.Dimensions.Add(count);
            envelope.Fields.Add(items);
            envelope.Fields.Add(Word(CHANGE_COUNTER_BOTTOM, "Change counter (bottom)"));

            foreach (int pack in Packs)
            {
                int bodySize, bodyAlign;
                if (body.SizeByPack == null || !body.SizeByPack.TryGetValue(pack, out bodySize) ||
                    body.AlignByPack == null || !body.AlignByPack.TryGetValue(pack, out bodyAlign))
                    continue;

                int wordAlign = Math.Min(2, pack);
                int itemAlign = Math.Max(1, Math.Min(bodyAlign, pack));
                long offset = 0;
                for (int i = 0; i < HEADER_WORDS; i++)
                {
                    offset = AlignUp(offset, wordAlign);
                    envelope.Fields[i].OffsetByPack[pack] = (int)offset;
                    offset += 2;
                }
                offset = AlignUp(offset, itemAlign);
                items.OffsetByPack[pack] = checked((int)offset);
                offset += (long)bodySize * count;
                offset = AlignUp(offset, wordAlign);
                envelope.Fields[envelope.Fields.Count - 1].OffsetByPack[pack] = checked((int)offset);
                offset += 2;
                int structAlign = Math.Max(wordAlign, itemAlign);
                envelope.SizeByPack[pack] = checked((int)AlignUp(offset, structAlign));
                envelope.AlignByPack[pack] = structAlign;
            }
            return envelope;
        }

        /// <summary>
        /// Size by Pack of an event: the envelope when <paramref name="plcBuffer"/>, otherwise the struct; empty without
        /// struct.
        /// </summary>
        public static Dictionary<int, int> EventSizeByPack(StructDefinition body, bool plcBuffer, int? bufferDim)
        {
            if (body == null || body.SizeByPack == null)
                return new Dictionary<int, int>();
            if (!plcBuffer)
                return new Dictionary<int, int>(body.SizeByPack);
            return new Dictionary<int, int>(Build(body.Name, body, PlcDefaults.BufferCount(bufferDim)).SizeByPack);
        }

        private static StructFieldDefinition Word(string name, string comment)
        {
            return new StructFieldDefinition
            {
                Name = name,
                Kind = FieldPrimitiveKind.UInt16,
                TypeName = "WORD",
                Comment = comment
            };
        }

        private static long AlignUp(long value, int align)
        {
            return (value + align - 1) / align * align;
        }
    }
}
