using System;
using System.Collections.Generic;

namespace DLang
{
    public class ParseError : Exception {
        public int Line;
        public int Column;

        public ParseError(string message, int line, int column) : base(message) {
            Line = line;
            Column = column;
        }
    }

    public class Parser {
        private readonly List<Token> _tokens;
        private int _pos;

        public Parser(List<Token> tokens) { 
            _tokens = tokens; 
        }

        private Token Current { 
            get { 
                return _tokens[_pos]; 
            } 
        }

        private Token Next { 
            get { 
                return _tokens[Math.Min(_pos + 1, _tokens.Count - 1)]; 
            } 
        }

        private bool Check(TokenType type) { 
            return Current.Type == type; 
        }

        private Token Advance() { 
            return _tokens[_pos++]; 
        }

        private bool Match(TokenType type) {
            if (!Check(type)) {
                return false;
            }
            _pos++;
            return true;
        }

        private Token Expect(TokenType type, string what) {
            if (Check(type)) {
                return Advance();
            }
            throw new ParseError(
                "expected " + what + ", found '" + Current.LexemeText() + "'",
                Current.Line, Current.Column);
        }

        private void SkipSeparators() {
            while (Check(TokenType.NewLine) || Check(TokenType.Semicolon)) {
                _pos++;
            }
        }

        private Node Make(string kind, string text) {
            return new Node(kind, text, Current.Line, Current.Column);
        }

        public Node ParseProgram() {
            Node program = Make("Program", "");
            SkipSeparators();

            while (!Check(TokenType.EndOfFile)) {
                program.Add(ParseStatement());
                SkipSeparators();
            }

            return program;
        }

        private Node ParseBody() {
            Node body = Make("Body", "");
            SkipSeparators();

            while (!Check(TokenType.End) && !Check(TokenType.Else) && !Check(TokenType.EndOfFile)) {
                body.Add(ParseStatement());
                SkipSeparators();
            }

            return body;
        }

        private Node ParseStatement() {
            switch (Current.Type) {
                case TokenType.Var: return ParseDeclaration();
                case TokenType.If: return ParseIf();
                case TokenType.While: return ParseWhile();
                case TokenType.For: return ParseFor();
                case TokenType.Loop: return ParseInfiniteLoop();
                case TokenType.Exit: return ParseExit();
                case TokenType.Return: return ParseReturn();
                case TokenType.Print: return ParsePrint();
                default: return ParseAssignment();
            }
        }

        private Node ParseDeclaration() {
            Node declaration = Make("Declaration", "");
            Advance();                                   

            do {
                Token name = Expect(TokenType.Identifier, "a variable name");
                Node definition = new Node("VarDef", name.Lexeme, name.Line, name.Column);

                if (Match(TokenType.Assign)) {
                    definition.Add(ParseExpression());
                }

                declaration.Add(definition);
            }
            while (Match(TokenType.Comma));

            return declaration;
        }

        private Node ParseAssignment() {
            Node target = ParseReference();

            if (Match(TokenType.Assign)) {
                Node assignment = new Node("Assignment", "", target.Line, target.Column);
                assignment.Add(target);
                assignment.Add(ParseExpression());
                return assignment;
            }

            Node statement = new Node("ExpressionStatement", "", target.Line, target.Column);
            statement.Add(target);
            return statement;
        }

        private Node ParseIf() {
            Node node = Make("If", "");
            Advance();                                   // if

            node.Add(WrapExpression("Condition", ParseExpression()));

            if (Match(TokenType.Arrow)) {
                node.Kind = "IfShort";
                Node thenPart = new Node("Then", "", Current.Line, Current.Column);
                thenPart.Add(ParseStatement());
                node.Add(thenPart);
                return node;
            }

            Expect(TokenType.Then, "'then' or '=>'");
            node.Add(Wrap("Then", ParseBody()));

            if (Match(TokenType.Else)) {
                node.Add(Wrap("Else", ParseBody()));
            }

            Expect(TokenType.End, "'end' closing the if statement");
            return node;
        }

        private Node ParseWhile() {
            Node node = Make("While", "");
            Advance();                                   

            node.Add(WrapExpression("Condition", ParseExpression()));
            node.Add(ParseLoopBody());
            return node;
        }

        private Node ParseFor() {
            Node node = Make("For", "");
            Advance();                                   

            if (Check(TokenType.Identifier) && Next.Type == TokenType.In) {
                node.Text = Current.Lexeme;              
                Advance();                               
                Advance();                             
            }

            Node first = ParseExpression();

            if (Match(TokenType.Range)) {
                node.Add(WrapExpression("From", first));
                node.Add(WrapExpression("To", ParseExpression()));
            }
            else {
                node.Add(WrapExpression("Over", first));
            }

            node.Add(ParseLoopBody());
            return node;
        }

        private Node ParseInfiniteLoop() {
            Node node = Make("InfiniteLoop", "");
            node.Add(ParseLoopBody());
            return node;
        }

        private Node ParseLoopBody() {
            Expect(TokenType.Loop, "'loop'");
            Node body = Wrap("LoopBody", ParseBody());
            Expect(TokenType.End, "'end' closing the loop");
            return body;
        }

        private Node ParseExit() {
            Node node = Make("Exit", "");
            Advance();
            return node;
        }

        private Node ParseReturn() {
            Node node = Make("Return", "");
            Advance();

            if (!Check(TokenType.NewLine) && !Check(TokenType.Semicolon) &&
                !Check(TokenType.End) && !Check(TokenType.Else) && !Check(TokenType.EndOfFile)) {
                    node.Add(ParseExpression());
                }

            return node;
        }

        private Node ParsePrint() {
            Node node = Make("Print", "");
            Advance();

            do { 
                node.Add(ParseExpression()); 
            }
            while (Match(TokenType.Comma));

            return node;
        }

        private Node ParseExpression() {
            Node left = ParseRelation();

            while (Check(TokenType.Or) || Check(TokenType.And) || Check(TokenType.Xor)) {
                Token op = Advance();
                Node binary = new Node("Binary", op.Lexeme, op.Line, op.Column);
                binary.Add(left);
                binary.Add(ParseRelation());
                left = binary;
            }

            return left;
        }

        private Node ParseRelation() {
            Node left = ParseFactor();

            if (Check(TokenType.Less) || Check(TokenType.LessEqual) ||
                Check(TokenType.Greater) || Check(TokenType.GreaterEqual) ||
                Check(TokenType.Equal) || Check(TokenType.NotEqual)) {
                    Token op = Advance();
                    Node binary = new Node("Binary", op.Lexeme, op.Line, op.Column);
                    binary.Add(left);
                    binary.Add(ParseFactor());
                    return binary;
                }

            return left;
        }

        private Node ParseFactor() {
            Node left = ParseTerm();

            while (Check(TokenType.Plus) || Check(TokenType.Minus)) {
                Token op = Advance();
                Node binary = new Node("Binary", op.Lexeme, op.Line, op.Column);
                binary.Add(left);
                binary.Add(ParseTerm());
                left = binary;
            }

            return left;
        }

        private Node ParseTerm() {
            Node left = ParseUnary();

            while (Check(TokenType.Star) || Check(TokenType.Slash)) {
                Token op = Advance();
                Node binary = new Node("Binary", op.Lexeme, op.Line, op.Column);
                binary.Add(left);
                binary.Add(ParseUnary());
                left = binary;
            }

            return left;
        }

        private Node ParseUnary() {
            if (Check(TokenType.Plus) || Check(TokenType.Minus) || Check(TokenType.Not)) {
                Token op = Advance();
                Node unary = new Node("Unary", op.Lexeme, op.Line, op.Column);
                unary.Add(ParsePrimary());
                return unary;
            }

            Node operand = ParsePrimary();

            if (Match(TokenType.Is)) {
                Node check = new Node("Is", ParseTypeIndicator(), operand.Line, operand.Column);
                check.Add(operand);
                return check;
            }

            return operand;
        }

        private string ParseTypeIndicator() {
            switch (Current.Type) {
                case TokenType.IntType:
                case TokenType.RealType:
                case TokenType.BoolType:
                case TokenType.StringType:
                case TokenType.None:
                case TokenType.Func:
                    return Advance().Lexeme;

                case TokenType.LeftBracket:
                    Advance();
                    Expect(TokenType.RightBracket, "']' of the array type []");
                    return "[]";

                case TokenType.LeftBrace:
                    Advance();
                    Expect(TokenType.RightBrace, "'}' of the tuple type {}");
                    return "{}";

                default:
                    throw new ParseError(
                        "expected a type after 'is', found '" + Current.LexemeText() + "'",
                        Current.Line, Current.Column);
            }
        }

        private Node ParsePrimary() {
            Token token = Current;

            switch (token.Type) {
                case TokenType.IntegerLiteral:
                    Advance();
                    return new Node("Int", token.Lexeme, token.Line, token.Column);

                case TokenType.RealLiteral:
                    Advance();
                    return new Node("Real", token.Lexeme, token.Line, token.Column);

                case TokenType.StringLiteral:
                    Advance();
                    return new Node("String", (string)token.Value, token.Line, token.Column);

                case TokenType.True:
                case TokenType.False:
                    Advance();
                    return new Node("Bool", token.Lexeme, token.Line, token.Column);

                case TokenType.None:
                    Advance();
                    return new Node("None", "", token.Line, token.Column);

                case TokenType.LeftBracket: return ParseArray();
                case TokenType.LeftBrace: return ParseTuple();
                case TokenType.Func: return ParseFunction();

                case TokenType.LeftParen:
                    Advance();
                    Node inner = ParseExpression();
                    Expect(TokenType.RightParen, "')'");
                    return inner;

                case TokenType.Identifier: return ParseReference();

                default:
                    throw new ParseError(
                        "expected an expression, found '" + token.LexemeText() + "'",
                        token.Line, token.Column);
            }
        }

        private Node ParseArray() {
            Node node = Make("Array", "");
            Advance();                                  

            if (!Check(TokenType.RightBracket)) {
                do { 
                    node.Add(ParseExpression()); 
                }
                while (Match(TokenType.Comma));
            }

            Expect(TokenType.RightBracket, "']' closing the array");
            return node;
        }

        private Node ParseTuple() {
            Node node = Make("Tuple", "");
            Advance();                                 

            if (!Check(TokenType.RightBrace)) {
                do {
                    Node element = Make("Element", "");

                    if (Check(TokenType.Identifier) && Next.Type == TokenType.Assign) {
                        element.Text = Current.Lexeme;   
                        Advance();                       
                        Advance();                      
                    }

                    element.Add(ParseExpression());
                    node.Add(element);
                }
                while (Match(TokenType.Comma));
            }

            Expect(TokenType.RightBrace, "'}' closing the tuple");
            return node;
        }

        private Node ParseFunction() {
            Node node = Make("Function", "");
            Advance();                                   

            if (Match(TokenType.LeftParen)) {
                Node parameters = Make("Parameters", "");

                if (!Check(TokenType.RightParen)) {
                    do {
                        Token name = Expect(TokenType.Identifier, "a parameter name");
                        parameters.Add(new Node("Parameter", name.Lexeme, name.Line, name.Column));
                    }
                    while (Match(TokenType.Comma));
                }

                Expect(TokenType.RightParen, "')' closing the parameter list");
                node.Add(parameters);
            }

            if (Match(TokenType.Arrow)) {
                node.Add(Wrap("ShortBody", ParseExpression()));
                return node;
            }

            Expect(TokenType.Is, "'is' or '=>' before the function body");
            node.Add(Wrap("FunBody", ParseBody()));
            Expect(TokenType.End, "'end' closing the function");
            return node;
        }

        private Node ParseReference() {
            Token name = Expect(TokenType.Identifier, "a name");
            Node reference = new Node("Name", name.Lexeme, name.Line, name.Column);

            while (true) {
                if (Match(TokenType.LeftBracket)) {
                    Node index = new Node("Index", "", reference.Line, reference.Column);
                    index.Add(reference);
                    index.Add(ParseExpression());
                    Expect(TokenType.RightBracket, "']' closing the index");
                    reference = index;
                } else if (Match(TokenType.LeftParen)) {
                    Node call = new Node("Call", "", reference.Line, reference.Column);
                    call.Add(reference);

                    if (!Check(TokenType.RightParen)) {
                        Node arguments = Make("Arguments", "");
                        do { 
                            arguments.Add(ParseExpression()); 
                        }
                        while (Match(TokenType.Comma));
                        call.Add(arguments);
                    }

                    Expect(TokenType.RightParen, "')' closing the call");
                    reference = call;
                } else if (Match(TokenType.Dot)) {
                    Token member = Current;

                    if (member.Type != TokenType.Identifier && member.Type != TokenType.IntegerLiteral) {
                        throw new ParseError(
                            "expected a tuple element name or number after '.', found '"
                            + member.LexemeText() + "'", member.Line, member.Column);
                    }

                    Advance();
                    Node field = new Node("Field", member.Lexeme, reference.Line, reference.Column);
                    field.Add(reference);
                    reference = field;
                } else {
                    return reference;
                }
            }
        }

        private Node Wrap(string kind, Node child) {
            Node wrapper = new Node(kind, "", child.Line, child.Column);
            wrapper.Add(child);
            return wrapper;
        }

        private Node WrapExpression(string kind, Node expression) {
            Node wrapper = new Node(kind, "", expression.Line, expression.Column);
            wrapper.Add(expression);
            return wrapper;
        }
    }
}
