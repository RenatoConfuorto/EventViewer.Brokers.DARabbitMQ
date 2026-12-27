using System;
using DARabbitMQ.Common.Definitions.Analysis;

namespace Library_DARabbitMQ.Parsing
{
    /// <summary>
    /// Computes struct layouts with the MSVC rules for each Pack: member alignment = min(natural alignment, pack),
    /// struct alignment = largest member alignment, size rounded up to it. A #pragma pack in the source overrides the
    /// Pack for that struct; nested structs use their own layout under the same Pack.
    /// </summary>
    internal static class LayoutCalculator
    {
        /// <summary>
        /// Pack values computed for every struct.
        /// </summary>
        public static readonly int[] Packs = { 1, 2, 4, 8, 16 };

        /// <summary>
        /// Fills SizeByPack, AlignByPack and the field offsets. Every nested struct must already be laid out.
        /// </summary>
        public static void Compute(StructDefinition definition, Func<string, StructDefinition> findStruct)
        {
            foreach (int pack in Packs)
            {
                int effectivePack = definition.PragmaPack ?? pack;
                long offset = 0;
                int structAlign = 1;
                foreach (StructFieldDefinition field in definition.Fields)
                {
                    long elementSize;
                    int naturalAlign;
                    if (field.Kind == FieldPrimitiveKind.Struct)
                    {
                        StructDefinition nested = findStruct(field.NestedStructName);
                        elementSize = nested.SizeByPack[pack];
                        naturalAlign = nested.AlignByPack[pack];
                    }
                    else
                    {
                        elementSize = BuiltinTypes.SizeOf(field.Kind);
                        naturalAlign = (int)elementSize;
                    }

                    int align = Math.Max(1, Math.Min(naturalAlign, effectivePack));
                    long count = 1;
                    foreach (int dimension in field.Dimensions)
                    {
                        count *= dimension;
                    }

                    offset = AlignUp(offset, align);
                    field.OffsetByPack[pack] = checked((int)offset);
                    offset += elementSize * count;
                    structAlign = Math.Max(structAlign, align);
                }

                definition.SizeByPack[pack] = checked((int)AlignUp(offset, structAlign));
                definition.AlignByPack[pack] = structAlign;
            }
        }

        private static long AlignUp(long value, int align)
        {
            return (value + align - 1) / align * align;
        }
    }
}
