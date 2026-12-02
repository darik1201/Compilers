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

var factor := 3
var scale := func (x) => x * factor
print scale(7)
