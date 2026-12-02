using System;

namespace DLang
{
    public static class AstPrinter
    {
        public static void Print(Node node)
        {
            Walk(node, "", true, true);
        }

        private static void Walk(Node node, string prefix, bool isLast, bool isRoot)
        {
            string childPrefix;

            if (isRoot) {
                Console.WriteLine(Label(node));
                childPrefix = "";
            }
            else {
                Console.WriteLine(prefix + (isLast ? "`- " : "|- ") + Label(node));
                childPrefix = prefix + (isLast ? "   " : "|  ");
            }

            for (int i = 0; i < node.Children.Count; i++)
                Walk(node.Children[i], childPrefix, i == node.Children.Count - 1, false);
        }

        private static string Label(Node node)
        {
            if (string.IsNullOrEmpty(node.Text))
                return node.Kind;
            return node.Kind + "  " + node.Text;
        }
    }
}
