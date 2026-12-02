var range_start := 1       
for range_start..3 loop print "tick" end

var real_number := 1.5      
var almost := 12.0 + 0.75

var ops := 1 <= 2 and 3 >= 2 and 4 /= 5 and 6 = 6
var divide := 10 / 3        
var lambda := func (q) => q

var quoted := "he said 'hi' loudly"
var other := 'she replied "quietly"'

print ops, divide, lambda(0), quoted, other; print almost
