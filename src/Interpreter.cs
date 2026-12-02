using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Globalization;

namespace DLang {
    public class Interpreter {
        private class Environment {
            public Dictionary<string, object> Values = new Dictionary<string, object>();
            public Environment Parent;

            public Environment(Environment parent) {
                Parent = parent;
            }

            public object Get(string name) {
                if (Values.ContainsKey(name)) {
                    return Values[name];
                }
                if (Parent != null) {
                    return Parent.Get(name);
                }

                throw new Exception("undefined variable: " + name);
            }

            public void Set(string name, object value) {
                if (Values.ContainsKey(name)) {
                    Values[name] = value;
                    return;
                }
                if (Parent != null && Parent.Has(name)) {
                    Parent.Set(name, value);
                    return;
                }

                throw new Exception("undefined variable: " + name);
            }

            public bool Has(string name) {
                return Values.ContainsKey(name) || (Parent != null && Parent.Has(name));
            }
        }

        private class Function {
            public Node Node;
            public Environment Closure;
            public Function(Node node, Environment closure) { 
                Node = node; Closure = closure; 
            }
        }

        public class ArrayValue {
            public Dictionary<int, object> Items = new Dictionary<int, object>();
        }

        private class TupleValue {
            public List<object> Items = new List<object>();
            public Dictionary<string, int> Names = new Dictionary<string, int>();
        }

        private class ReturnSignal : Exception {
            public object Value;
            public ReturnSignal(object value) {
                Value = value;
            }
        }

        private class ExitSignal : Exception { }

        private Environment _env = new Environment(null);

        public void Run(Node tree) {
            _env = new Environment(null);
            Execute(tree);
        }

        private void Execute(Node node) {
            switch (node.Kind) {
                case "Program":
                case "Declaration":
                case "LoopBody":
                case "Then":
                case "Else":
                case "FunBody":
                    foreach (Node child in node.Children) {
                        Execute(child);
                    }
                    break;

                case "Body":
                    Environment previous = _env;
                    _env = new Environment(previous);
                    try { 
                        foreach (Node child in node.Children) {
                            Execute(child); 
                        }
                    }
                    finally { 
                        _env = previous; 
                    }
                    break;

                case "VarDef":
                    _env.Values[node.Text] = node.Children.Count == 0 ? null : Evaluate(node.Children[0]);
                    break;

                case "Assignment":
                    Assign(node.Children[0], Evaluate(node.Children[1]));
                    break;

                case "ExpressionStatement":
                    Evaluate(node.Children[0]);
                    break;

                case "Print":
                    List<string> parts = new List<string>();
                    foreach (Node child in node.Children) {
                        parts.Add(Show(Evaluate(child)));
                    }
                    Console.WriteLine(string.Join(" ", parts));
                    break;

                case "If":
                case "IfShort":
                    if (Truthy(Evaluate(node.Children[0].Children[0]))) {
                        Execute(node.Children[1]);
                    } else if (node.Children.Count > 2) {
                        Execute(node.Children[2]);
                    }
                    break;

                case "While":
                    while (Truthy(Evaluate(node.Children[0].Children[0]))) {
                        try { 
                            Execute(node.Children[1]); 
                        }
                        catch (ExitSignal) { 
                            break; 
                        }
                    }
                    break;

                case "InfiniteLoop":
                    while (true) {
                        try { 
                            Execute(node.Children[0]); 
                        }
                        catch (ExitSignal) { 
                            break; 
                        }
                    }
                    break;

                case "For":
                    ExecuteFor(node);
                    break;

                case "Exit":
                    throw new ExitSignal();

                case "Return":
                    throw new ReturnSignal(node.Children.Count == 0 ? null : Evaluate(node.Children[0]));

                default:
                    throw new Exception("unsupported statement: " + node.Kind);
            }
        }

        private void ExecuteFor(Node node) {
            List<object> values = new List<object>();
            if (node.Children[0].Kind == "From") {
                int start = IndexNumber(Evaluate(node.Children[0].Children[0]));
                int end = IndexNumber(Evaluate(node.Children[1].Children[0]));
                for (int i = start; i <= end; i++) {
                    values.Add((long)i);
                }
            } else {
                object collection = Evaluate(node.Children[0].Children[0]);
                if (collection is ArrayValue array) {
                    foreach (int key in SortedKeys(array)) {
                        values.Add(array.Items[key]);
                    }
                } else if (collection is TupleValue tuple) {
                    values.AddRange(tuple.Items);
                } else {
                    throw new Exception("for requires a range, array or tuple");
                }
            }

            Environment previous = _env;
            _env = new Environment(previous);
            try {
                if (node.Text != "") {
                    _env.Values[node.Text] = null;
                }
                foreach (object value in values) {
                    if (node.Text != "") {
                        _env.Values[node.Text] = value;
                    }

                    try { 
                        Execute(node.Children[node.Children.Count - 1]); 
                    }
                    catch (ExitSignal) { 
                        break; 
                    }
                }
            }
            finally { 
                _env = previous; 
            }
        }

        private void Assign(Node target, object value)
        {
            if (target.Kind == "Name") { 
                _env.Set(target.Text, value); return; 
            }
            if (target.Kind == "Index") {
                object receiver = Evaluate(target.Children[0]);
                if (receiver is ArrayValue array) {
                    int index = IndexNumber(Evaluate(target.Children[1]));
                    if (index < 1) { 
                        throw new Exception("array index must be >= 1");
                    }
                    array.Items[index] = value;
                    return;
                }
            }
            if (target.Kind == "Field") {
                object receiver = Evaluate(target.Children[0]);
                if (receiver is TupleValue tuple) {
                    int index = TupleIndex(tuple, target.Text);
                    tuple.Items[index] = value;
                    return;
                }
            }
            throw new Exception("invalid assignment target");
        }

        private object Evaluate(Node node) {
            switch (node.Kind) {
                case "Int": 
                    return long.Parse(node.Text, CultureInfo.InvariantCulture);
                case "Real": 
                    return double.Parse(node.Text, CultureInfo.InvariantCulture);
                case "String": 
                    return node.Text;
                case "Bool": 
                    return node.Text == "true";
                case "None": 
                    return null;
                case "Name": 
                    return _env.Get(node.Text);
                case "Unary": {
                    object value = Evaluate(node.Children[0]);
                    if (node.Text == "not") {
                        return !Truthy(value);
                    }
                    if (node.Text == "+") { 
                        return value;
                    }
                    if (node.Text == "-") { 
                        if (value is long integer) {
                            return -integer;
                        } 
                        return -Number(value); 
                    }
                    break;
                }
                case "Binary": 
                    return Binary(node);
                case "Is": 
                    return IsType(Evaluate(node.Children[0]), node.Text);
                case "Array": {
                    ArrayValue array = new ArrayValue();
                    for (int i = 0; i < node.Children.Count; i++) {
                        array.Items[i + 1] = Evaluate(node.Children[i]);
                    }
                    return array;
                }
                case "Tuple": {
                    TupleValue tuple = new TupleValue();
                    foreach (Node child in node.Children) {
                        tuple.Items.Add(Evaluate(child.Children[0]));
                        if (child.Text != "") {
                            tuple.Names[child.Text] = tuple.Items.Count - 1;
                        }
                    }
                    return tuple;
                }
                case "Index": {
                    object receiver = Evaluate(node.Children[0]);
                    int index = IndexNumber(Evaluate(node.Children[1]));
                    if (receiver is ArrayValue array) {
                        if (!array.Items.ContainsKey(index)) {
                            return null;
                        }
                        return array.Items[index];
                    }
                    throw new Exception("indexing requires an array");
                }
                case "Field": {
                    object receiver = Evaluate(node.Children[0]);
                    if (receiver is TupleValue tuple) {
                        return tuple.Items[TupleIndex(tuple, node.Text)];
                    }
                    throw new Exception("field access requires a tuple");
                }
                case "Function": 
                    return new Function(node, _env);
                case "Call": 
                    return Call(node);
            }
            throw new Exception("unsupported expression: " + node.Kind);
        }

        private object Call(Node node) {
            object target = Evaluate(node.Children[0]);
            if (!(target is Function fn)) {
                throw new Exception("value is not a function");
            }

            List<object> arguments = new List<object>();
            if (node.Children.Count > 1) {
                foreach (Node child in node.Children[1].Children) {
                    arguments.Add(Evaluate(child));
                }
            }

            Node parameters = null;
            Node body = null;
            foreach (Node child in fn.Node.Children) {
                if (child.Kind == "Parameters") { 
                    parameters = child;
                }
                else {
                    body = child;
                }
            }

            int expected = parameters == null ? 0 : parameters.Children.Count;
            if (arguments.Count != expected) {
                throw new Exception("wrong number of function arguments");
            }

            Environment previous = _env;
            _env = new Environment(fn.Closure);
            try {
                for (int i = 0; i < expected; i++) {
                    _env.Values[parameters.Children[i].Text] = arguments[i];
                }

                if (body.Kind == "ShortBody") {
                    return Evaluate(body.Children[0]);
                }
                try { 
                    Execute(body); 
                }
                catch (ReturnSignal signal) { 
                    return signal.Value; 
                }
                return null;
            }
            finally { 
                _env = previous; 
            }
        }

        private object Binary(Node node) {
            object left = Evaluate(node.Children[0]);
            if (node.Text == "and") {
                return Truthy(left) && Truthy(Evaluate(node.Children[1]));
            }
            if (node.Text == "or") {
                return Truthy(left) || Truthy(Evaluate(node.Children[1]));
            }
            if (node.Text == "xor") {
                return Truthy(left) ^ Truthy(Evaluate(node.Children[1]));
            }

            object right = Evaluate(node.Children[1]);
            if (node.Text == "=") {
                return Equal(left, right);
            }
            if (node.Text == "/=") {
                return !Equal(left, right);
            }

            if (node.Text == "+") {
                if (left is string || right is string) {
                    return Show(left) + Show(right);
                }
                if (left is ArrayValue a && right is ArrayValue b) {
                    ArrayValue joined = new ArrayValue();
                    int index = 1;
                    foreach (int key in SortedKeys(a)) {
                        joined.Items[index++] = a.Items[key];
                    }
                    foreach (int key in SortedKeys(b)) {
                        joined.Items[index++] = b.Items[key];
                    }
                    return joined;
                }
                if (left is TupleValue t1 && right is TupleValue t2) {
                    TupleValue joined = new TupleValue();
                    joined.Items.AddRange(t1.Items);
                    foreach (var entry in t1.Names) {
                        joined.Names[entry.Key] = entry.Value;
                    }
                    foreach (var entry in t2.Names) {
                        joined.Names[entry.Key] = entry.Value + t1.Items.Count;
                    }
                    joined.Items.AddRange(t2.Items);
                    return joined;
                }
            }

            if (left is long x && right is long y) {
                switch (node.Text) {
                    case "+": 
                        return x + x;
                    case "-": 
                        return x - y;
                    case "*": 
                        return x * y;
                    case "/": 
                        if (y == 0) {
                            throw new Exception("division by zero"); 
                        }
                        return x / y;
                }
            }

            double aNumber = Number(left);
            double bNumber = Number(right);
            switch (node.Text) {
                case "+": 
                    return aNumber + bNumber;
                case "-": 
                    return aNumber - bNumber;
                case "*": 
                    return aNumber * bNumber;
                case "/": 
                    if (bNumber == 0) {
                        throw new Exception("division by zero"); 
                    }
                    return aNumber / bNumber;
                case "<": 
                    return aNumber < bNumber;
                case "<=": 
                    return aNumber <= bNumber;
                case ">": 
                    return aNumber > bNumber;
                case ">=": 
                    return aNumber >= bNumber;
            }
            throw new Exception("unsupported operator: " + node.Text);
        }

        private static bool Equal(object left, object right) {
            if (left == null || right == null) {
                return left == right;
            }
            if (IsNumber(left) && IsNumber(right)) {
                return Number(left) == Number(right);
            }

            return object.Equals(left, right);
        }

        private static bool IsNumber(object value) {
            return value is long || value is double;
        }

        private static double Number(object value) {
            if (value is long integer) {
                return integer;
            }
            if (value is double real) {
                return real;
            }

            throw new Exception("expected a number");
        }

        private static int IndexNumber(object value) {
            double number = Number(value);
            if (number < int.MinValue || number > int.MaxValue || number != Math.Truncate(number)) {
                throw new Exception("expected an integer index");
            }
            return (int)number;
        }

        private static bool Truthy(object value) {
            if (value is bool flag) {
                return flag;
            }
            throw new Exception("expected a boolean");
        }

        private static int TupleIndex(TupleValue tuple, string name) {
            if (int.TryParse(name, out int position)) {
                if (position >= 1 && position <= tuple.Items.Count) {
                    return position - 1;
                }
            } else if (tuple.Names.ContainsKey(name)) {
                return tuple.Names[name];
            }
            throw new Exception("undefined tuple field: " + name);
        }

        private static bool IsType(object value, string name) {
            switch (name) {
                case "int": 
                    return value is long;
                case "real": 
                    return value is double;
                case "bool": 
                    return value is bool;
                case "string": 
                    return value is string;
                case "none": 
                    return value == null;
                case "func": 
                    return value is Function;
                case "[]": 
                    return value is ArrayValue;
                case "{}": 
                    return value is TupleValue;
            }
            return false;
        }

        private static List<int> SortedKeys(ArrayValue array) {
            List<int> keys = new List<int>(array.Items.Keys);
            keys.Sort();
            return keys;
        }

        private static string Show(object value) {
            if (value == null) {
                return "none";
            }
            if (value is bool flag) {
                return flag ? "true" : "false";
            }
            if (value is double real) {
                return real.ToString("G", CultureInfo.InvariantCulture);
            }
            if (value is long integer) {
                return integer.ToString(CultureInfo.InvariantCulture);
            }
            if (value is string str) {
                return str;
            }
            if (value is Function) {
                return "<function>";
            }
            if (value is ArrayValue array) {
                List<string> items = new List<string>();
                foreach (int key in SortedKeys(array)) {
                    items.Add(Show(array.Items[key]));
                }
                return "[" + string.Join(", ", items) + "]";
            }
            if (value is TupleValue tuple) {
                List<string> items = new List<string>();
                foreach (object item in tuple.Items) {
                    items.Add(Show(item));
                }
                return "{" + string.Join(", ", items) + "}";
            }
            return value.ToString();
        }
    
    }
}
