using System.Globalization;

namespace DLang
{
    public class Token
    {
        public TokenType Type { get; private set; }
        public string Lexeme { get; private set; }
        public object Value { get; private set; }
        public int Line { get; private set; }
        public int Column { get; private set; }

        public Token(TokenType type, string lexeme, object value, int line, int column)
        {
            Type = type;
            Lexeme = lexeme;
            Value = value;
            Line = line;
            Column = column;
        }

        public string ValueText()
        {
            if (Value == null)
                return "";
            if (Value is double)
                return ((double)Value).ToString("0.0###############", CultureInfo.InvariantCulture);
            if (Value is string)
                return "\"" + (string)Value + "\"";
            return Value.ToString();
        }

        public string LexemeText()
        {
            if (Type == TokenType.NewLine)
                return "\\n";
            if (Type == TokenType.EndOfFile)
                return "<eof>";
            return Lexeme;
        }

        public override string ToString()
        {
            return string.Format("{0}:{1} {2} '{3}'", Line, Column, Type, LexemeText());
        }
    }
}
