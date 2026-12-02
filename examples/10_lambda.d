var inc := func (x) => x + 1
var square := func (x) => x * x
var apply := func (f, value) => f(value)

print inc(41)
print square(7)
print apply(square, 5)
print apply(func (x) => x - 1, 100)
