var add := func (a, b) is
    return a + b
end

var max := func (a, b) is
    if a > b then
        return a
    else
        return b
    end
end

var shout := func is
    print "no parameters at all"
end

print add(2, 3)
print max(10, 4)
shout()
