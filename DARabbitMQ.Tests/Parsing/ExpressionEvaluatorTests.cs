using System.Collections.Generic;
using Library_DARabbitMQ.Parsing;
using Xunit;

namespace DARabbitMQ.Tests.Parsing
{
    public class ExpressionEvaluatorTests
    {
        private static List<Token> Tokens(string text)
        {
            return Tokenizer.Tokenize(text, "e.h")[0].Tokens;
        }

        private static MacroTable Macros(params string[] definitions)
        {
            var table = new MacroTable();
            foreach (string d in definitions)
            {
                int eq = d.IndexOf('=');
                table.Define(new MacroDefinition { Name = d.Substring(0, eq), Body = Tokens(d.Substring(eq + 1)), DefinedAt = 0 });
            }
            return table;
        }

        private static ExpressionResult Eval(string text, MacroTable macros = null, bool preprocessor = false,
            IDictionary<string, long> manual = null)
        {
            return new ExpressionEvaluator(macros ?? new MacroTable(), null, manual).Evaluate(Tokens(text), 1, preprocessor);
        }

        [Theory]
        [InlineData("1 + 2 * 3", 7)]
        [InlineData("(1 + 2) * 3", 9)]
        [InlineData("10 / 3", 3)]
        [InlineData("10 % 3", 1)]
        [InlineData("-4 + ~0", -5)]
        [InlineData("1 << 4 | 1", 17)]
        [InlineData("0xF0 & 0x3C ^ 1", 0x31)]
        [InlineData("3 > 2 && 2 >= 2", 1)]
        [InlineData("3 < 2 || 0", 0)]
        [InlineData("!5", 0)]
        [InlineData("1 ? 5 : 6", 5)]
        [InlineData("0 ? 5 : 6", 6)]
        [InlineData("010", 8)]
        [InlineData("0x10UL", 16)]
        [InlineData("'A'", 65)]
        [InlineData("1 == 1 != 0", 1)]
        public void Operators(string expression, long expected)
        {
            ExpressionResult r = Eval(expression);
            Assert.True(r.Success, r.Error);
            Assert.Equal(expected, r.Value);
        }

        [Fact]
        public void Macros_AreExpandedRecursively()
        {
            ExpressionResult r = Eval("B * 2", Macros("A=4", "B=(A*2+1)"));
            Assert.True(r.Success, r.Error);
            Assert.Equal(18, r.Value);
        }

        [Fact]
        public void MacroCycle_IsAnErrorNotAStackOverflow()
        {
            ExpressionResult r = Eval("X", Macros("X=Y+1", "Y=X"));
            Assert.False(r.Success);
            Assert.Contains("recursive", r.Error);
        }

        [Fact]
        public void UndefinedIdentifier_IsReportedAsMissingConstant()
        {
            ExpressionResult r = Eval("UNDEF_CONST + 1");
            Assert.False(r.Success);
            Assert.Contains("UNDEF_CONST", r.MissingConstants);
        }

        [Fact]
        public void ManualConstants_AreUsed()
        {
            ExpressionResult r = Eval("MAXN * 2", null, false, new Dictionary<string, long> { { "MAXN", 21 } });
            Assert.True(r.Success, r.Error);
            Assert.Equal(42, r.Value);
        }

        [Fact]
        public void PreprocessorMode_DefinedAndUndefinedIdentifiersAreZero()
        {
            MacroTable macros = Macros("A=1");
            Assert.Equal(1, Eval("defined(A) && !defined B", macros, true).Value);
            ExpressionResult r = Eval("UNKNOWN + 3", macros, true);
            Assert.True(r.Success, r.Error);
            Assert.Equal(3, r.Value);
        }

        [Fact]
        public void DivisionByZero_IsAnError()
        {
            Assert.False(Eval("1 / 0").Success);
        }
    }
}
