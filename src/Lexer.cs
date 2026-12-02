using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace DLang
{
    public class Lexer
    {
        private readonly string _source;
        private readonly List<Token> _tokens = new List<Token>();
        private readonly List<string> _errors = new List<string>();

        private int _pos;       
        private int _line = 1; 
        private int _column = 1;

        private static readonly Dictionary<string, TokenType> Keywords =
            new Dictionary<string, TokenType>(StringComparer.Ordinal)
            {
                { "var",    TokenType.Var },
                { "if",     TokenType.If },
                { "then",   TokenType.Then },
                { "else",   TokenType.Else },
                { "end",    TokenType.End },
                { "while",  TokenType.While },
                { "for",    TokenType.For },
                { "in",     TokenType.In },
                { "loop",   TokenType.Loop },
                { "exit",   TokenType.Exit },
                { "return", TokenType.Return },
                { "print",  TokenType.Print },
                { "func",   TokenType.Func },
                { "is",     TokenType.Is },
                { "and",    TokenType.And },
                { "or",     TokenType.Or },
                { "xor",    TokenType.Xor },
                { "not",    TokenType.Not },
                { "true",   TokenType.True },
                { "false",  TokenType.False },
                { "none",   TokenType.None },
                { "int",    TokenType.IntType },
                { "real",   TokenType.RealType },
                { "bool",   TokenType.BoolType },
                { "string", TokenType.StringType }
            };

        public Lexer(string source)
        {
            _source = source ?? string.Empty;
        }

        public IList<string> Errors { get { return _errors; } }
        public bool HasErrors { get { return _errors.Count > 0; } }

        public List<Token> Tokenize()
        {
            while (!IsAtEnd())
                ScanToken();

            AddToken(TokenType.EndOfFile, "", null, _line, _column);
            return _tokens;
        }

        private void ScanToken()
        {
            char c = Peek();

            if (c == '\n')
            {
                int line = _line, column = _column;
                Advance();
                if (_tokens.Count > 0 && LastType() != TokenType.NewLine)
                    AddToken(TokenType.NewLine, "\n", null, line, column);
                return;
            }

            if (c == ' ' || c == '\t' || c == '\r')
            {
                Advance();
                return;
            }

            if (c == '/' && PeekNext() == '/')
            {
                while (!IsAtEnd() && Peek() != '\n')
                    Advance();
                return;
            }

            if (IsDigit(c))
            {
                ScanNumber();
                return;
            }

            if (IsIdentifierStart(c))
            {
                ScanIdentifier();
                return;
            }

            if (c == '"' || c == '\'')
            {
                ScanString();
                return;
            }

            ScanOperator();
        }

        private void ScanNumber()
        {
            int start = _pos, line = _line, column = _column;

            while (IsDigit(Peek()))
                Advance();

            bool isReal = false;
            if (Peek() == '.' && IsDigit(PeekNext()))
            {
                isReal = true;
                Advance();                       
                while (IsDigit(Peek()))
                    Advance();
            }

            string lexeme = _source.Substring(start, _pos - start);

            if (isReal)
            {
                double real;
                if (double.TryParse(lexeme, NumberStyles.Float, CultureInfo.InvariantCulture, out real))
                    AddToken(TokenType.RealLiteral, lexeme, real, line, column);
                else
                    AddError("malformed real literal '" + lexeme + "'", lexeme, line, column);
            }
            else
            {
                int integer;
                if (int.TryParse(lexeme, NumberStyles.Integer, CultureInfo.InvariantCulture, out integer))
                    AddToken(TokenType.IntegerLiteral, lexeme, integer, line, column);
                else
                    AddError("integer literal '" + lexeme + "' does not fit into 32 bits", lexeme, line, column);
            }
        }

        private void ScanIdentifier()
        {
            int start = _pos, line = _line, column = _column;

            while (IsIdentifierPart(Peek()))
                Advance();

            string lexeme = _source.Substring(start, _pos - start);

            TokenType type;
            if (Keywords.TryGetValue(lexeme, out type))
                AddToken(type, lexeme, null, line, column);
            else
                AddToken(TokenType.Identifier, lexeme, null, line, column);
        }

        private void ScanString()
        {
            int start = _pos, line = _line, column = _column;
            char quote = Advance();
            StringBuilder value = new StringBuilder();

            while (!IsAtEnd() && Peek() != quote && Peek() != '\n')
            {
                if (Peek() == '\\')
                {
                    Advance();
                    char escaped = IsAtEnd() ? '\0' : Advance();
                    switch (escaped)
                    {
                        case 'n':  value.Append('\n'); break;
                        case 't':  value.Append('\t'); break;
                        case 'r':  value.Append('\r'); break;
                        case '\\': value.Append('\\'); break;
                        case '"':  value.Append('"');  break;
                        case '\'': value.Append('\''); break;
                        default:   value.Append('\\').Append(escaped); break;
                    }
                }
                else
                {
                    value.Append(Advance());
                }
            }

            if (IsAtEnd() || Peek() == '\n')
            {
                string broken = _source.Substring(start, _pos - start);
                AddError("unterminated string literal", broken, line, column);
                return;
            }

            Advance();                         
            string lexeme = _source.Substring(start, _pos - start);
            AddToken(TokenType.StringLiteral, lexeme, value.ToString(), line, column);
        }

        private void ScanOperator()
        {
            int line = _line, column = _column;
            char c = Advance();
            char next = Peek();

            switch (c)
            {
                case ':':
                    if (next == '=') { Advance(); AddToken(TokenType.Assign, ":=", null, line, column); }
                    else AddError("':' is only allowed as a part of ':='", ":", line, column);
                    return;

                case '<':
                    if (next == '=') { Advance(); AddToken(TokenType.LessEqual, "<=", null, line, column); }
                    else AddToken(TokenType.Less, "<", null, line, column);
                    return;

                case '>':
                    if (next == '=') { Advance(); AddToken(TokenType.GreaterEqual, ">=", null, line, column); }
                    else AddToken(TokenType.Greater, ">", null, line, column);
                    return;

                case '=':
                    if (next == '>') { Advance(); AddToken(TokenType.Arrow, "=>", null, line, column); }
                    else AddToken(TokenType.Equal, "=", null, line, column);
                    return;

                case '/':
                    if (next == '=') { Advance(); AddToken(TokenType.NotEqual, "/=", null, line, column); }
                    else AddToken(TokenType.Slash, "/", null, line, column);
                    return;

                case '.':
                    if (next == '.') { Advance(); AddToken(TokenType.Range, "..", null, line, column); }
                    else AddToken(TokenType.Dot, ".", null, line, column);
                    return;

                case '+': AddToken(TokenType.Plus, "+", null, line, column); return;
                case '-': AddToken(TokenType.Minus, "-", null, line, column); return;
                case '*': AddToken(TokenType.Star, "*", null, line, column); return;
                case ',': AddToken(TokenType.Comma, ",", null, line, column); return;
                case ';': AddToken(TokenType.Semicolon, ";", null, line, column); return;
                case '(': AddToken(TokenType.LeftParen, "(", null, line, column); return;
                case ')': AddToken(TokenType.RightParen, ")", null, line, column); return;
                case '[': AddToken(TokenType.LeftBracket, "[", null, line, column); return;
                case ']': AddToken(TokenType.RightBracket, "]", null, line, column); return;
                case '{': AddToken(TokenType.LeftBrace, "{", null, line, column); return;
                case '}': AddToken(TokenType.RightBrace, "}", null, line, column); return;

                default:
                    AddError("unexpected character '" + c + "'", c.ToString(), line, column);
                    return;
            }
        }

        private bool IsAtEnd()
        {
            return _pos >= _source.Length;
        }

        private char Peek()
        {
            return _pos < _source.Length ? _source[_pos] : '\0';
        }

        private char PeekNext()
        {
            return _pos + 1 < _source.Length ? _source[_pos + 1] : '\0';
        }

        private char Advance()
        {
            char c = _source[_pos++];
            if (c == '\n') { _line++; _column = 1; }
            else { _column++; }
            return c;
        }

        private static bool IsDigit(char c)
        {
            return c >= '0' && c <= '9';
        }

        private static bool IsIdentifierStart(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_';
        }

        private static bool IsIdentifierPart(char c)
        {
            return IsIdentifierStart(c) || IsDigit(c);
        }

        private TokenType LastType()
        {
            return _tokens[_tokens.Count - 1].Type;
        }

        private void AddToken(TokenType type, string lexeme, object value, int line, int column)
        {
            _tokens.Add(new Token(type, lexeme, value, line, column));
        }

        private void AddError(string message, string lexeme, int line, int column)
        {
            _errors.Add(string.Format("[{0}:{1}] {2}", line, column, message));
            _tokens.Add(new Token(TokenType.Error, lexeme, message, line, column));
        }
    }
}
