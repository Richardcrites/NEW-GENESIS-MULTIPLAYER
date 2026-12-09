--[[
    Stay With Me - Sleep Freeze Fix: "Sleep now (safe)"

    Puts your character to sleep directly, with the same steps the game takes
    at the very end of going to bed (fall-asleep time from your tiredness,
    bed quality and traits; fade out; speed the clock up). It never runs the
    game's Sleep click (ISWorldObjectContextMenu.onSleep), which is where the
    freeze was logged, nor any mod's hook on it.

    Best used after Rest on a bed (Rest works): right-click the bed, choose
    "Sleep now (safe)". Works without a bed too (counts as the floor).

    Refuses, like the game does, if you are not tired enough or a zombie is
    chasing you or very close. Your Stay With Me companion is parked first
    (if "Hide companion while you go to sleep" is on) and comes back when you
    wake. Every step writes a "[SWMSleepNow]" line to console.txt.
    Singleplayer only.
]]

SWMSleepFix = SWMSleepFix or {}
local F = SWMSleepFix
local S = {}
F.sleepNow = S

S.MIN_FATIGUE = 0.3

local function say(text) print("[SWMSleepNow] " .. tostring(text)) end

local function text(key, fallback)
    local s = nil
    pcall(function() s = getTextOrNull(key) end)
    if s == nil or s == "" then return fallback end
    return s
end

local function multiplayer()
    local mp = false
    pcall(function() mp = isClient() == true or isServer() == true end)
    return mp
end

local function fatigueOf(p)
    local f = nil
    pcall(function() f = p:getStats():get(CharacterStat.FATIGUE) end)   -- Build 42
    if f == nil then pcall(function() f = p:getStats():getFatigue() end) end -- older builds
    return tonumber(f)
end

local function hasTrait(p, name)
    local yes = false
    pcall(function() yes = p:hasTrait(CharacterTrait[name]) == true end)
    if not yes then pcall(function() yes = p:HasTrait(name) == true end) end
    return yes
end

local function bedTypeOf(bed)
    if bed == nil then return nil end
    local t = nil
    pcall(function() t = bed:getProperties():Val("BedType") end)
    if t == nil then pcall(function() t = bed:getProperties():get("BedType") end) end
    if t == nil or t == "" then return nil end
    return t
end

-- First object under the click that is a bed.
function S.findBed(worldobjects)
    if type(worldobjects) ~= "table" then return nil end
    for _, o in ipairs(worldobjects) do
        if bedTypeOf(o) ~= nil then return o end
        -- the clicked square may hold the bed as another object
        local sq = nil
        pcall(function() sq = o:getSquare() end)
        if sq ~= nil then
            local found = nil
            pcall(function()
                local objs = sq:getObjects()
                for i = 0, objs:size() - 1 do
                    local x = objs:get(i)
                    if found == nil and bedTypeOf(x) ~= nil then found = x end
                end
            end)
            if found ~= nil then return found end
        end
    end
    return nil
end

local function danger(p)
    local close, chasing = 0, 0
    pcall(function()
        local st = p:getStats()
        close = tonumber(st:getNumVeryCloseZombies()) or 0
        chasing = tonumber(st:getNumChasingZombies()) or 0
    end)
    return close > 0 or chasing > 0
end

local function parkCompanion()
    if type(F.option) == "function" and F.option("HideOnSleep", true) == false then return end
    local B = rawget(_G, "Bridge")
    if type(B) ~= "table" or B.mp == true then return end
    local parked = false
    pcall(function()
        if B.alive() == true and B.kind == "zombie" then parked = B.sleepParkNow() == true end
    end)
    if parked then say("companion parked; she comes back when you wake") end
end

-- Hours to sleep, as the game works it out.
local function hoursFor(p, bedType)
    local f = fatigueOf(p) or 0.5
    local lo, hi = math.floor(f * 10), math.floor(f * 13)
    if hi < lo then hi = lo end
    local hours = lo + 1
    pcall(function() hours = ZombRand(lo, hi + 1) + 1 end)
    if bedType == "goodBed" then hours = hours - 1 end
    if bedType == "badBed" then hours = hours + 1 end
    if bedType == "floor" then hours = hours * 0.7 end
    if hasTrait(p, "Insomniac") then hours = hours * 0.5 end
    if hasTrait(p, "NeedsLessSleep") then hours = hours * 0.75 end
    if hasTrait(p, "NeedsMoreSleep") then hours = hours * 1.18 end
    if hours > 16 then hours = 16 end
    if hours < 3 then hours = 3 end
    return hours
end

function S.sleep(playerNum, bed)
    if multiplayer() then say("singleplayer only"); return false end
    local p = getSpecificPlayer(playerNum or 0)
    if p == nil then return false end
    local asleep = false
    pcall(function() asleep = p:isAsleep() == true end)
    if asleep then return false end

    local f = fatigueOf(p)
    if f ~= nil and f < S.MIN_FATIGUE then
        pcall(function() p:Say(text("IGUI_SWMSleepNow_NotTired", "I'm not tired enough.")) end)
        say(string.format("refused: not tired (fatigue %.2f)", f))
        return false
    end
    if danger(p) then
        pcall(function() p:Say(text("IGUI_SWMSleepNow_Danger", "Not with zombies this close.")) end)
        say("refused: a zombie is chasing or very close")
        return false
    end

    say("step 1/5: clearing actions")
    pcall(function() ISTimedActionQueue.clear(p) end)
    parkCompanion()

    local bedType = bedTypeOf(bed) or (bed ~= nil and "averageBed") or "floor"
    pcall(function() if p:getVehicle() ~= nil then bedType = "averageBed" end end)
    say("step 2/5: bed " .. tostring(bedType))
    pcall(function() p:setBed(bed) end)
    pcall(function() p:setBedType(bedType) end)

    local hours = hoursFor(p, bedType)
    local wake = hours
    pcall(function() wake = hours + GameTime.getInstance():getTimeOfDay() end)
    if wake >= 24 then wake = wake - 24 end
    say(string.format("step 3/5: sleeping %.1f hours", hours))
    pcall(function() p:setForceWakeUpTime(tonumber(wake)) end)
    pcall(function() p:setAsleepTime(0.0) end)
    local ok, err = pcall(function() p:setAsleep(true) end)
    if not ok then say("could not set asleep: " .. tostring(err)); return false end
    pcall(function() getSleepingEvent():setPlayerFallAsleep(p, hours) end)

    say("step 4/5: fade out")
    pcall(function()
        local num = p:getPlayerNum()
        UIManager.setFadeBeforeUI(num, true)
        UIManager.FadeOut(num, 1)
    end)

    say("step 5/5: speeding up time")
    pcall(function()
        if IsoPlayer.allPlayersAsleep() then UIManager.getSpeedControls():SetCurrentGameSpeed(3) end
    end)
    say("asleep")
    return true
end

local function onMenu(playerNum, context, worldobjects, test)
    if test or context == nil or multiplayer() then return end
    local p = getSpecificPlayer(playerNum)
    if p == nil then return end
    local asleep = false
    pcall(function() asleep = p:isAsleep() == true end)
    if asleep then return end
    local bed = S.findBed(worldobjects)
    local label = bed ~= nil and text("IGUI_SWMSleepNow_Bed", "Sleep now (safe)")
        or text("IGUI_SWMSleepNow_Floor", "Sleep now on the floor (safe)")
    local o = context:addOption(label, nil, function()
        local ok, err = pcall(S.sleep, playerNum, bed)
        if not ok then say("failed: " .. tostring(err)) end
    end)
    pcall(function()
        local tip = ISToolTip:new()
        tip:initialise()
        tip.description = text("IGUI_SWMSleepNow_tooltip",
            "Goes straight to sleep without the game's Sleep click, which freezes with some mods. Best after Rest on the bed.")
        o.toolTip = tip
    end)
end

if Events ~= nil and Events.OnFillWorldObjectContextMenu ~= nil then
    Events.OnFillWorldObjectContextMenu.Add(function(...)
        local ok, err = pcall(onMenu, ...)
        if not ok then say("menu failed: " .. tostring(err)) end
    end)
end
