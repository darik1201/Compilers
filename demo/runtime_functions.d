var makeCounter := func (start) is
    var current := start
    return func is
        current := current + 1
        return current
    end
end
var counter := makeCounter(10)
print counter()
print counter()
var add := func (a, b) => a + b
print add(2, 3)
