using System;
using System.Collections.Generic;
using System.Globalization;

namespace DLang {
    public class Analyzer {
        public List<string> Errors = new List<string>();
        public int Folded;
        public int SimplifiedIfs;

        public void Check(Node tree) {
            Errors.Clear();
            CheckNode(tree, 0, 0);
        }

        public void CheckNode(Node node, int loops, int functions) {
            if (node.Kind == "Exit" && loops == 0) {
                Error(node, "exit can be only used inside a loop");
            }
            if (node.Kind == "Return" && functions == 0) {
                Error(node, "return can be only used inside a function");
            }
            if (node.Kind == "Function") {
                foreach (Node child in node.Children) {
                    CheckNode(child, 0, functions + 1);
                }
                return;
            }
            if (node.Kind == "While" || node.Kind == "For" || node.Kind == "InfiniteLoop") {
                foreach (Node child in node.Children) {
                    CheckNode(child, loops + (child.Kind == "LoopBody" ? 1 : 0), functions);
                }
                return;
            }

            foreach (Node child in node.Children) {
                CheckNode(child, loops, functions);
            } 
        }

        private void Error(Node node, string message) {
            Errors.Add("[" + node.Line + ":" + node.Column + "] " + message);
        }

        public Node Optimize(Node tree) {
            Folded = 0;
            SimplifiedIfs = 0;
            return OptimizeNode(tree);
        }

        private Node OptimizeNode(Node node) {
            for (int i = 0; i < node.Children.Count; i++) {
                node.Children[i] = OptimizeNode(node.Children[i]);
            }

            if (node.Kind == "Binary" && node.Children.Count == 2) {
                Node a = node.Children[0];
                Node b = node.Children[1];
                if ((a.Kind == "Int" || a.Kind == "Real") && (b.Kind == "Int" || b.Kind == "Real") &&
                double.TryParse(a.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double x) &&
                double.TryParse(b.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double y) &&
                Math.Abs(x) <= 9007199254740991d && Math.Abs(y) <= 9007199254740991d) {
                    double result;
                    if (node.Text == "+") {
                        result = x + y;
                    } else if (node.Text == "-") {
                        result = x - y;
                    } else if (node.Text == "*") {
                        result = x * y;
                    } else if (node.Text == "/" && y != 0) {
                        result = x / y;
                    } else {
                        return node;
                    }

                    if (!double.IsNaN(result) && !double.IsInfinity(result)) {
                        bool integers = a.Kind == "Int" && b.Kind == "Int";
                        if (integers && node.Text != "/" && Math.Abs(result) <= 9007199254740991d &&
                        result == Math.Truncate(result)) {
                            Folded++;
                            return new Node("Int", result.ToString("0", CultureInfo.InvariantCulture), node.Line, node.Column);
                        } 
                        if (!integers) {
                            Folded++;
                            return new Node("Real", result.ToString("R", CultureInfo.InvariantCulture), node.Line, node.Column);
                        }
                    }
                }
            }
            if (node.Kind == "Binary" && node.Children.Count == 2) {
                Node a = node.Children[0];
                Node b = node.Children[1];
                if (a.Kind == "Var" && (b.Kind=="Int" || b.Kind == "Real")) {
                    return new Node("Var", a.Text, a.Line, a.Column);
                }
            }
            

            if ((node.Kind == "If" || node.Kind == "IfShort") && node.Children.Count >= 2) {
                Node condition = node.Children[0];
                if (condition.Kind == "Condition" && condition.Children.Count == 1 && 
                condition.Children[0].Kind == "Bool") {
                    bool yes = condition.Children[0].Text == "true";
                    Node branch = null;
                    if (yes) {
                        branch = node.Children[1];
                    } else if (node.Children.Count >= 3) {
                        branch = node.Children[2];
                    }

                    Node replacement = new Node("Body", "", node.Line, node.Column);
                    if (branch != null) {
                        if (branch.Children.Count == 1 && branch.Children[0].Kind == "Body") {
                            replacement.Children.AddRange(branch.Children[0].Children);
                        } else {
                            replacement.Children.AddRange(branch.Children);
                        }
                    }

                    SimplifiedIfs++;
                    return replacement;
                }
            }

            return node;
        }
    }
}