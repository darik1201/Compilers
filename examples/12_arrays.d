var t := []
t[10] := 25
t[100] := func (x) => x + 1
t[1000] := {a := 1, b := 2.7}

print t[10]
print t[100](41)
print t[1000].b

var first := [1, 2, 3]
var second := [4, 5]
var joined := first + second
print joined[1], joined[5]
