var sum := 0
for i in 1..3 loop
    sum := sum + i
end
print "sum:", sum

var count := 0
loop
    count := count + 1
    if count = 2 => exit
end
print "count:", count
