using System.Linq;
using Library_DARabbitMQ.Parsing;
using Xunit;

namespace DARabbitMQ.Tests.Parsing
{
    public class TokenizerTests
    {
        [Fact]
        public void LineComment_IsKeptAsTrailingComment()
        {
            var lines = Tokenizer.Tokenize("#define L2L2_X 10 // goes with L2L2_X_T", "a.h");
            Assert.Single(lines);
            Assert.Equal("goes with L2L2_X_T", lines[0].Comment);
            Assert.Equal(new[] { "#", "define", "L2L2_X", "10" }, lines[0].Tokens.Select(t => t.Text));
            Assert.True(lines[0].IsDirective);
        }

        [Fact]
        public void BlockComments_AreRemovedAndLineNumbersKept()
        {
            string text = "int a; /* one\r\n two\r\n three */ int b;\nint c; /* tail */";
            var lines = Tokenizer.Tokenize(text, "a.h");
            Assert.Equal(4, lines.Count);
            Assert.Equal(new[] { "int", "a", ";" }, lines[0].Tokens.Select(t => t.Text));
            Assert.Empty(lines[1].Tokens);
            Assert.Equal(new[] { "int", "b", ";" }, lines[2].Tokens.Select(t => t.Text));
            Assert.Equal(3, lines[2].Tokens[0].Line);
            Assert.Equal(4, lines[3].Number);
            Assert.Equal("tail", lines[3].Comment);
            Assert.All(lines.SelectMany(l => l.Tokens), t => Assert.Equal("a.h", t.File));
        }

        [Fact]
        public void LineSplicing_JoinsLinesAndKeepsFirstLineNumber()
        {
            var lines = Tokenizer.Tokenize("#define A \\\n  (1 + \\\n 2)\nint x;", "a.h");
            Assert.Equal(2, lines.Count);
            Assert.Equal(1, lines[0].Number);
            Assert.Equal(new[] { "#", "define", "A", "(", "1", "+", "2", ")" }, lines[0].Tokens.Select(t => t.Text));
            Assert.Equal(4, lines[1].Number);
        }

        [Fact]
        public void TokenKinds_AndPunctuators()
        {
            var tokens = Tokenizer.Tokenize("x = 0x1Fu << 2 >= 'a' \"s\\\"q\" 1.5e+3 ...", "a.h")[0].Tokens;
            Assert.Equal(new[] { "x", "=", "0x1Fu", "<<", "2", ">=", "'a'", "\"s\\\"q\"", "1.5e+3", "..." }, tokens.Select(t => t.Text));
            Assert.Equal(TokenKind.Identifier, tokens[0].Kind);
            Assert.Equal(TokenKind.Number, tokens[2].Kind);
            Assert.Equal(TokenKind.Punctuator, tokens[3].Kind);
            Assert.Equal(TokenKind.CharLiteral, tokens[6].Kind);
            Assert.Equal(TokenKind.StringLiteral, tokens[7].Kind);
            Assert.Equal(TokenKind.Number, tokens[8].Kind);
        }

        [Fact]
        public void CommentMarkersInsideStrings_AreNotComments()
        {
            var line = Tokenizer.Tokenize("char* s = \"// not /* a comment\";", "a.h")[0];
            Assert.Null(line.Comment);
            Assert.Contains(line.Tokens, t => t.Kind == TokenKind.StringLiteral);
        }
    }
}
