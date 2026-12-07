local upval0 = {}
upval0.__index = upval0
function upval0.new(arg1)
   local var0 = {}
   var0.name = arg1.name
   var0.items = {}
   print(`Store created with name {var0.name}`)
   return setmetatable(var0, upval0)
end

function upval0.addItem(arg1, arg2)
   local var0 = table.clone(arg2)
   table.insert(arg1.items, var0)
   print(`Item created with name {var0.name}`)
end

local var26 = {}
var26.name = "Shoes"
local var1 = upval0.new(var26)
local var31 = {}
var31.name = "Nike"
var31.stock = 99999
var31.cost = 50
var1:addItem(var31)
local var3 = {}
var3.name = "Gucci"
var3.stock = 10
var3.cost = 500
var1:addItem(var3)
return upval0
