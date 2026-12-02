using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace DLang
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            var files = new List<string>();
            bool showTokens = false;
            bool showSource = false;
            bool hideNewlines = false;
            bool analyze = false;
            bool optimize = false;
            bool run = false;

            foreach (string arg in args)
            {
                if (arg == "--tokens") showTokens = true;
                else if (arg == "--analyze") analyze = true;
                else if (arg == "--optimize") { analyze = true; optimize = true; }
                else if (arg == "--run") { analyze = true; run = true; }
                else if (arg == "--source") showSource = true;
                else if (arg == "--hide-newlines") hideNewlines = true;
                else if (arg == "-h" || arg == "--help") { Usage(); return 0; }
                else files.Add(arg);
            }

            if (files.Count == 0) { Usage(); return 1; }

            int exitCode = 0;
            foreach (string path in files)
            {
                if (!File.Exists(path))
                {
                    Console.Error.WriteLine("file not found: " + path);
                    exitCode = 1;
                    continue;
                }

                if (!Process(path, showTokens, showSource, hideNewlines, analyze, optimize, run))
                    exitCode = 1;
            }

            return exitCode;
        }

        private static bool Process(string path, bool showTokens, bool showSource, bool hideNewlines, bool analyze, bool optimize, bool run)
        {
            string source = File.ReadAllText(path);

            Console.WriteLine();
            Console.WriteLine("=== " + Path.GetFileName(path) + " ===");

            if (showSource)
            {
                Console.WriteLine();
                string[] lines = source.Replace("\r\n", "\n").Split('\n');
                for (int i = 0; i < lines.Length; i++)
                    Console.WriteLine(string.Format("{0,4} | {1}", i + 1, lines[i]));
            }

            var lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();

            if (lexer.HasErrors)
            {
                Console.WriteLine();
                foreach (string error in lexer.Errors)
                    Console.WriteLine("  lexical error " + error);
                Console.WriteLine();
                Console.WriteLine("parsing skipped: fix the lexical errors first");
                return false;
            }

            if (showTokens)
            {
                PrintTokens(tokens, hideNewlines);
                return true;
            }

            try
            {
                var parser = new Parser(tokens);
                Node tree = parser.ParseProgram();

                if (analyze) {
                    var analyzer = new Analyzer();
                    analyzer.Check(tree);
                    if (analyzer.Errors.Count > 0) {
                        foreach (string error in analyzer.Errors)
                            Console.WriteLine("semantic error " + error);
                        return false;
                    }
                    Console.WriteLine("semantic checks passed");
                    if (optimize) {
                        Console.WriteLine("before optimization:");
                        AstPrinter.Print(tree);
                        tree = analyzer.Optimize(tree);
                        Console.WriteLine("folded expressions: " + analyzer.Folded);
                        Console.WriteLine("simplified ifs: " + analyzer.SimplifiedIfs);
                        Console.WriteLine("after optimization:");
                    }
                }

                if (run) {
                    Console.WriteLine("program output:");
                    new Interpreter().Run(tree);
                    return true;
                }

                Console.WriteLine();
                AstPrinter.Print(tree);
                Console.WriteLine();
                Console.WriteLine(Count(tree) + " nodes, parsed successfully");
                return true;
            }
            catch (Exception error) when (!(error is ParseError))
            {
                Console.WriteLine("runtime error: " + error.Message);
                return false;
            }
            catch (ParseError error)
            {
                Console.WriteLine();
                Console.WriteLine(string.Format("syntax error [{0}:{1}] {2}",
                    error.Line, error.Column, error.Message));
                return false;
            }
        }

        private static int Count(Node node)
        {
            int total = 1;
            foreach (Node child in node.Children)
                total += Count(child);
            return total;
        }

        private static void PrintTokens(List<Token> tokens, bool hideNewlines)
        {
            Console.WriteLine();
            Console.WriteLine(Row("#", "LINE:COL", "TOKEN TYPE", "LEXEME", "VALUE"));
            Console.WriteLine(new string('-', 78));

            int index = 0;
            foreach (Token token in tokens)
            {
                if (hideNewlines && token.Type == TokenType.NewLine) continue;

                index++;
                Console.WriteLine(Row(index.ToString(),
                    token.Line + ":" + token.Column,
                    token.Type.ToString(),
                    token.LexemeText(),
                    token.ValueText()));
            }

            Console.WriteLine(new string('-', 78));
            Console.WriteLine(tokens.Count + " tokens");
        }

        private static string Row(string a, string b, string c, string d, string e)
        {
            var line = new StringBuilder();
            line.Append(Pad(a, 4));
            line.Append(Pad(b, 10));
            line.Append(Pad(c, 18));
            line.Append(Pad(d, 26));
            line.Append(e);
            return line.ToString().TrimEnd();
        }

        private static string Pad(string text, int width)
        {
            if (text.Length >= width) return text.Substring(0, width - 2) + "… ";
            return text.PadRight(width);
        }

        private static void Usage()
        {
            Console.WriteLine("D language compiler front-end");
            Console.WriteLine("usage: dlexer <file.d> [more files...] [options]");
            Console.WriteLine();
            Console.WriteLine("  (default)         parse the file and print the syntax tree");
            Console.WriteLine("  --run             interpret and execute the program" );
            Console.WriteLine("  --analyze         run semantic checks without changing the AST" );
            Console.WriteLine("  --optimize        run checks, then optimize and show before/after AST" );
            Console.WriteLine("  --tokens          print the token table instead");
            Console.WriteLine("  --source          print the numbered source first");
            Console.WriteLine("  --hide-newlines   omit NewLine tokens from the token table");
        }
    }
}
