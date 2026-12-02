using System.Collections.Generic;

namespace DLang
{
    public class Node
    {
        public string Kind;
        public string Text;
        public int Line;
        public int Column;
        public List<Node> Children = new List<Node>();

        public Node(string kind, string text, int line, int column) {
            Kind = kind;
            Text = text;
            Line = line;
            Column = column;
        }

        public Node Add(Node child) {
            if (child != null) {
                Children.Add(child);
            }
            return this;
        }
    }
}
