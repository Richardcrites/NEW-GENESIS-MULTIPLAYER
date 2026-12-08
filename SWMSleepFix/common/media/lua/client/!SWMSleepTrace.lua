--[[
    Stay With Me - Sleep Freeze Fix: sleep tracer

    Writes a "[SWMSleepTrace]" line to console.txt as each step of going to
    sleep begins and ends:
      - every function with "Sleep" or "Bed" in its name in the game's world
        context menu, ISCommonMenu and ContextualActionHandlers;
      - start / perform / complete / stop of every timed action, while armed
        (for two minutes after any of those sleep functions runs) or whenever
        the action's type mentions sleep, bed or rest;
      - the moment the player actually falls asleep and wakes.

    When the game freezes, the last "begin" line with no matching "end" names
    the step that never finished. Nothing is changed: every call is passed
    through with the same arguments and results.
]]

SWMSleepTrace = SWMSleepTrace or {}
local T = SWMSleepTrace

T.WINDOW_MS = 120000
T.wrapped = T.wrapped or {}

local function say(text) print("[SWMSleepTrace] " .. tostring(text)) end

local function now()
    local t = 0
    pcall(function() t = getTimestampMs() end)
    return t
end

function T.arm(why)
    if not T.armed() then say("armed by " .. tostring(why)) end
    T.armedUntil = now() + T.WINDOW_MS
end

function T.armed()
    return T.armedUntil ~= nil and now() < T.armedUntil
end

local function pack(...) return { n = select("#", ...), ... } end

-- Call fn, logging begin/end around it, keeping its results and its errors.
local function traced(label, fn, ...)
    say(label .. " begin")
    local res = pack(pcall(fn, ...))
    if not res[1] then
        say(label .. " ERROR: " .. tostring(res[2]))
        error(res[2], 0)
    end
    say(label .. " end")
    return unpack(res, 2, res.n)
end

local function sleepy(name)
    local s = string.lower(tostring(name))
    return string.find(s, "sleep", 1, true) ~= nil or string.find(s, "bed", 1, true) ~= nil
        or string.find(s, "rest", 1, true) ~= nil
end

-- Wrap every Sleep/Bed function of a table. Our own gate is skipped: it logs itself.
local function wrapTable(tableName)
    local tbl = rawget(_G, tableName)
    if type(tbl) ~= "table" then return 0 end
    local names = {}
    for k, v in pairs(tbl) do
        if type(k) == "string" and type(v) == "function" and sleepy(k) then names[#names + 1] = k end
    end
    local n = 0
    for _, k in ipairs(names) do
        local fn = tbl[k]
        local gate = SWMSleepFix ~= nil and SWMSleepFix.gate or nil
        if not T.wrapped[fn] and fn ~= gate then
            local label = tableName .. "." .. k
            local w = function(...)
                T.arm(label)
                return traced(label, fn, ...)
            end
            T.wrapped[w] = true
            if tableName == "ISWorldObjectContextMenu" and k == "onSleep" then T.outerOf = fn end
            tbl[k] = w
            n = n + 1
        end
    end
    return n
end

-- Give one timed action its own logging copies of its methods.
local function instrument(o)
    if type(o) ~= "table" or rawget(o, "__swmTraced") then return end
    rawset(o, "__swmTraced", true)
    local typ = tostring(o.Type or "?")
    local always = sleepy(typ)
    if always then T.arm("action " .. typ) end
    for _, m in ipairs({ "start", "perform", "complete", "stop" }) do
        local fn = o[m]
        if type(fn) == "function" then
            rawset(o, m, function(self, ...)
                if always or T.armed() then return traced(typ .. ":" .. m, fn, self, ...) end
                return fn(self, ...)
            end)
        end
    end
end

-- Log one function while armed (or always, for the entry points), keeping its behaviour.
local function wrapFn(tbl, key, label, arms)
    if type(tbl) ~= "table" then return false end
    local fn = tbl[key]
    if type(fn) ~= "function" or T.wrapped[fn] then return false end
    local w = function(...)
        if arms then T.arm(label) end
        if arms or T.armed() then return traced(label, fn, ...) end
        return fn(...)
    end
    T.wrapped[w] = true
    tbl[key] = w
    return true
end

-- Inner layers of the Sleep click, logged only while armed.
function T.installInner()
    local n = 0
    local function add(tbl, key, label) if wrapFn(tbl, key, label, false) then n = n + 1 end end
    add(rawget(_G, "luautils"), "walkAdj", "luautils.walkAdj")
    add(rawget(_G, "luautils"), "walkAdjAlt", "luautils.walkAdjAlt")
    add(rawget(_G, "luautils"), "walkToObject", "luautils.walkToObject")
    add(rawget(_G, "ISTimedActionQueue"), "clear", "ISTimedActionQueue.clear")
    add(rawget(_G, "ISTimedActionQueue"), "add", "ISTimedActionQueue.add")
    add(rawget(_G, "ISTimedActionQueue"), "addGetUpAndThen", "ISTimedActionQueue.addGetUpAndThen")
    local BS = rawget(_G, "BridgeSleep")
    if type(BS) == "table" then add(BS.talk, "goodnight", "StayWithMe goodnight") end
    local B = rawget(_G, "Bridge")
    if type(B) == "table" then
        add(B, "say", "StayWithMe say")
        add(B, "sleepParkNow", "StayWithMe sleepParkNow")
    end
    local BD = rawget(_G, "BridgeData")
    if type(BD) == "table" then add(BD, "owner", "StayWithMe owner") end
    local BM = rawget(_G, "BridgeMoments")
    if type(BM) == "table" then add(BM, "line", "StayWithMe line") end
    say("inner layers watched: " .. n)
end

function T.install()
    if T.installed then return end
    T.installed = true
    local n = 0
    for _, t in ipairs({ "ISWorldObjectContextMenu", "ISCommonMenu", "ContextualActionHandlers" }) do
        local ok, c = pcall(wrapTable, t)
        if ok then n = n + c else say("could not wrap " .. t .. ": " .. tostring(c)) end
    end
    if ISBaseTimedAction ~= nil and type(ISBaseTimedAction.new) == "function" then
        local baseNew = ISBaseTimedAction.new
        ISBaseTimedAction.new = function(...)
            local o = baseNew(...)
            pcall(instrument, o)
            return o
        end
        say("watching timed actions")
    else
        say("ISBaseTimedAction.new not found: timed actions not watched")
    end
    pcall(T.installInner)
    say("installed: " .. n .. " sleep functions wrapped")
end

-- The game's own Sleep click, before any mod wraps it (this file loads first):
-- "GAME onSleep begin" with no "end" means the freeze is in the game's code or
-- something it calls; no "GAME onSleep begin" at all means a mod's layer froze
-- before handing over.
require "ISUI/ISWorldObjectContextMenu"
if ISWorldObjectContextMenu ~= nil and not T.gameWrapped then
    T.gameWrapped = wrapFn(ISWorldObjectContextMenu, "onSleep", "GAME onSleep", true)
    if T.gameWrapped then T.gameWrapper = ISWorldObjectContextMenu.onSleep end
end

-- Install on the first tick, after every mod's OnGameStart has run,
-- so our logging sits outside the other mods' sleep hooks.
if Events ~= nil and Events.OnTick ~= nil then
    Events.OnTick.Add(function()
        if not T.installed then
            local ok, err = pcall(T.install)
            if not ok then say("install failed: " .. tostring(err)) end
        end
        local asleep = false
        pcall(function()
            local p = getSpecificPlayer(0)
            asleep = p ~= nil and p:isAsleep() == true
        end)
        if asleep ~= (T.wasAsleep == true) then
            say(asleep and "player is ASLEEP now" or "player woke up")
            T.wasAsleep = asleep
        end
    end)
end
if Events ~= nil and Events.OnGameStart ~= nil then
    Events.OnGameStart.Add(function() T.wasAsleep = false end)
end
