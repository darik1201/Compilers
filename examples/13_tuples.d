var t := {a := 1, b := 2, 3 + 4}

var x := t.b        
var y := t.2        
var z := t.3       

print x, y, z

t := t + {e := 3}   
print t.e

var mixed := {12.34, name := "sss", flag := false}
print mixed.1, mixed.name
