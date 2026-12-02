var numbers := [10, 20, 30, 40, 50]
var sum := 0

for element in numbers loop
    sum := sum + element
end

print "sum =", sum

var pair := {first := 1, second := 2}
for item in pair loop
    print item
end
