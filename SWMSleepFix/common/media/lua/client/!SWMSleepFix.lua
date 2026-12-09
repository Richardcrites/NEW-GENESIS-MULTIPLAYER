--[[
    Stay With Me - Sleep Freeze Fix (unofficial patch)

    The problem
    -----------
    Clicking Sleep froze the game. The freeze dump showed the main thread stuck
    in Lua inside the bed walk action's perform(), which is where the game calls
    ISWorldObjectContextMenu.onSleepWalkToComplete. Stay With Me (mod id Bridge)
    wraps that function, re-wraps it whenever another mod replaces it, and
    temporarily patches the Stats class so the zombie counters read 0 while its
    zombie-bodied companion stands near you.

    What this patch does (singleplayer only)
    ----------------------------------------
    1. Captures the game's own onSleepWalkToComplete before Stay With Me wraps
       it. The leading "!" in this file's name makes it load first.
    2. Replaces Stay With Me's sleep wrapper chain with one plain gate, and
       stops Stay With Me from wrapping it again.
    3. If your companion is near when you reach the bed: parks her (Stay With
       Me's own sleepParkNow, the same thing it does in multiplayer), waits a
       few ticks for the game to recount nearby zombies, then runs the game's
       own sleep check once, from OnTick instead of inside the bed action.
       Stay With Me brings her back when you wake, or straight away if the game
       refuses sleep (real zombies near, not tired, ...).
    4. With no companion near, the game's own sleep check runs directly.

    In multiplayer, or without Stay With Me, it does nothing.
    Every step writes a "[SWMSleepFix]" line to console.txt.
]]

require "ISUI/ISWorldObjectContextMenu"

SWMSleepFix = SWMSleepFix or {}
local F = SWMSleepFix

F.WAIT_MIN = 3     -- ticks to wait after parking before trying to sleep
F.WAIT_MAX = 90    -- stop waiting for the zombie counters after this many ticks
F.RECHECK = 60     -- ticks between checks that our gate is still in place
F.COMPANION_RANGE = 20

local function say(text) print("[SWMSleepFix] " .. tostring(text)) end

-- 1. The game's own sleep function, as it is before Stay With Me loads.
if F.vanilla == nil and ISWorldObjectContextMenu ~= nil
        and ISWorldObjectContextMenu.onSleepWalkToComplete ~= F.gate then
    F.vanilla = ISWorldObjectContextMenu.onSleepWalkToComplete
end
-- The game's own Sleep click, before any mod wraps it.
if F.gameOnSleep == nil and ISWorldObjectContextMenu ~= nil
        and type(ISWorldObjectContextMenu.onSleep) == "function" then
    F.gameOnSleep = ISWorldObjectContextMenu.onSleep
end
F.WALK_MS = 20000  -- companion stays parked this long waiting for you to reach the bed

local function swm()
    local B, BS = rawget(_G, "Bridge"), rawget(_G, "BridgeSleep")
    if B == nil or BS == nil then return nil, nil end
    return B, BS
end

local function multiplayer()
    local mp = false
    pcall(function() mp = isClient() == true or isServer() == true end)
    local B = rawget(_G, "Bridge")
    if B ~= nil and B.mp == true then mp = true end
    return mp
end

-- The real game function. If load order went wrong and we caught Stay With
-- Me's wrapper instead, use the original it saved.
local function gameSleep()
    local fn = F.vanilla
    local _, BS = swm()
    if BS ~= nil and fn ~= nil and type(BS.ours) == "table" and BS.ours[fn] then
        fn = BS.trueVanilla
    end
    if fn == F.gate then fn = nil end
    return fn
end

local function autoHide()
    if type(F.option) ~= "function" then return true end
    return F.option("HideOnSleep", true) ~= false
end

local function companionNear(playerObj)
    local B, BS = swm()
    if B == nil then return false end
    local near = false
    pcall(function()
        near = B.alive() == true and B.kind == "zombie"
            and BS.companionNear(playerObj, F.COMPANION_RANGE) == true
    end)
    return near
end

local function countersClear(playerObj)
    local clear = false
    pcall(function()
        local st = playerObj:getStats()
        clear = st:getNumVisibleZombies() == 0 and st:getNumChasingZombies() == 0
            and st:getNumVeryCloseZombies() == 0
    end)
    return clear
end

function F.callGame(player, bed)
    local fn = gameSleep()
    if type(fn) ~= "function" then
        say("the game's sleep function was not found; nothing done")
        return
    end
    F.running = true
    local ok, err = pcall(fn, player, bed)
    F.running = false
    if not ok then say("game sleep call failed: " .. tostring(err)) end
end

function F.clearPending()
    F.pending = nil
    local _, BS = swm()
    if BS ~= nil and type(BS.pending) == "table" and BS.pending.swmSleepFix then
        BS.pending = nil
    end
end

-- 2. The gate the bed walk action calls on arrival.
function F.gate(player, bed)
    if F.running or multiplayer() or swm() == nil then
        local fn = gameSleep()
        if type(fn) == "function" then return fn(player, bed) end
        return
    end
    local playerObj = getSpecificPlayer(player)
    if playerObj == nil then return end

    -- Parked at the Sleep click: keep her parked, just wait for the recount.
    if F.walking ~= nil then
        F.walking = nil
        local _, BS = swm()
        F.pending = { player = player, bed = bed, ticks = 0, swmSleepFix = true }
        BS.pending = F.pending
        say("sleep: reached the bed, companion already parked, waiting for the game to recount zombies")
        return
    end

    if not autoHide() or not companionNear(playerObj) then
        say("sleep: no companion near (or hiding on sleep is off), the game decides")
        F.callGame(player, bed)
        return
    end
    if F.pending ~= nil then
        say("sleep already pending, click ignored")
        return
    end

    local B, BS = swm()
    local parked = false
    pcall(function() parked = B.sleepParkNow() == true end)
    F.pending = { player = player, bed = bed, ticks = 0, swmSleepFix = true }
    -- While this is set, Stay With Me will not respawn her before you lie down.
    BS.pending = F.pending
    say("sleep: companion parked (" .. tostring(parked) .. "), waiting for the game to recount zombies")
end

local function nowMs()
    local t = 0
    pcall(function() t = getTimestampMs() end)
    return t
end

-- The game's own Sleep click, called directly: no mod's hook on it runs.
-- The tracer, if present, logs it as "GAME onSleep".
local function gameOnSleep()
    local T = rawget(_G, "SWMSleepTrace")
    if T ~= nil and type(T.gameWrapper) == "function" then return T.gameWrapper end
    return F.gameOnSleep
end

-- 0. Replaces the Sleep click: park her first, then the game's own Sleep code only.
function F.safeSleep(...)
    local fn = gameOnSleep()
    if type(fn) ~= "function" then
        say("the game's Sleep click function was not found; nothing done")
        return
    end
    if multiplayer() or swm() == nil then return fn(...) end
    local playerObj = getSpecificPlayer(0)
    if autoHide() and playerObj ~= nil and companionNear(playerObj) and F.walking == nil and F.pending == nil then
        local B, BS = swm()
        local parked = false
        pcall(function() parked = B.sleepParkNow() == true end)
        F.walking = { at = nowMs(), swmSleepFix = true }
        BS.pending = F.walking
        say("Sleep clicked: companion parked (" .. tostring(parked) .. ") before walking to the bed")
    else
        say("Sleep clicked: no companion near")
    end
    say("Sleep clicked: running the game's own Sleep code (mod hooks on the click skipped)")
    local res = { pcall(fn, ...) }
    if not res[1] then
        say("game Sleep click failed: " .. tostring(res[2]))
        F.walking = nil
        F.clearPending()
        return
    end
    say("Sleep clicked: the game's Sleep code returned")
    return unpack(res, 2)
end

-- 3. Finish the sleep outside the bed action.
function F.tick()
    local w = F.walking
    if w ~= nil and nowMs() - w.at > F.WALK_MS then
        F.walking = nil
        local _, BS = swm()
        if BS ~= nil and BS.pending == w then BS.pending = nil end
        say("did not reach the bed in time (cancelled, or the game said no): companion may come back")
    end
    local p = F.pending
    if p ~= nil then
        p.ticks = p.ticks + 1
        local playerObj = getSpecificPlayer(p.player)
        local gone = true
        pcall(function() gone = playerObj == nil or playerObj:isDead() == true end)
        if gone then
            F.clearPending()
            say("sleep dropped: player gone")
        elseif p.ticks >= F.WAIT_MIN then
            local clear = countersClear(playerObj)
            if clear or p.ticks >= F.WAIT_MAX then
                F.clearPending()
                say(clear and "counters clear after " .. p.ticks .. " ticks: sleeping the game's way"
                    or "counters still set after " .. p.ticks .. " ticks: the game decides")
                F.callGame(p.player, p.bed)
            end
        end
    end
    F.n = (F.n or 0) + 1
    if F.n == 1 then F.install("first tick")
    elseif F.n % F.RECHECK == 0 then F.install("check") end
end

-- Take over from Stay With Me's sleep wrapper (singleplayer only).
function F.install(when)
    if multiplayer() then return end
    local _, BS = swm()
    if BS == nil or ISWorldObjectContextMenu == nil then return end

    if not F.patchedSWM then
        F.patchedSWM = true
        -- No calm window: the Stats class is never patched.
        BS.calmEnabled = false
        -- Our gate parks her, so its menu option should not park her too.
        BS.ownsGate = function() return true end
        -- Its pending-sleep replay must not act on our marker.
        local tickPending = BS.tickPending
        BS.tickPending = function(...)
            local p = BS.pending
            if type(p) == "table" and p.swmSleepFix then return end
            if type(tickPending) == "function" then return tickPending(...) end
        end
        -- Never wrap the sleep function again on top of our gate.
        BS.wrap = function() end
        say("Stay With Me sleep wrapper switched off")
    end

    if type(gameOnSleep()) == "function" and ISWorldObjectContextMenu.onSleep ~= F.safeSleep then
        local T = rawget(_G, "SWMSleepTrace")
        local current = ISWorldObjectContextMenu.onSleep
        if not (T ~= nil and T.wrapped ~= nil and T.wrapped[current] and T.outerOf == F.safeSleep) then
            ISWorldObjectContextMenu.onSleep = F.safeSleep
            ISWorldObjectContextMenu.bridgeSleepTalkHooked = true
            say("Sleep click replaced (" .. tostring(when) .. "): mod hooks on it skipped")
        end
    end

    if ISWorldObjectContextMenu.onSleepWalkToComplete ~= F.gate then
        ISWorldObjectContextMenu.onSleepWalkToComplete = F.gate
        say("sleep gate installed (" .. tostring(when) .. "), game function "
            .. (type(gameSleep()) == "function" and "found" or "MISSING"))
    end
end

if Events ~= nil then
    if Events.OnGameStart ~= nil then
        Events.OnGameStart.Add(function()
            F.walking = nil
            F.pending = nil
            F.running = false
            local ok, err = pcall(F.install, "game start")
            if not ok then say("install failed: " .. tostring(err)) end
        end)
    end
    if Events.OnTick ~= nil then
        Events.OnTick.Add(function()
            local ok, err = pcall(F.tick)
            if not ok and not F.tickErrSaid then
                F.tickErrSaid = true
                say("tick failed: " .. tostring(err))
            end
        end)
    end
end

say("loaded, game sleep function " .. (F.vanilla ~= nil and "captured" or "NOT captured"))
