--[[
    Stay With Me - Sleep Freeze Fix: Hide / Bring back companion

    Stay With Me's companion is a zombie body, so the game counts her as a
    zombie near you: sleep and fast-forward refuse while she is close.

    "Hide companion" removes her body the same way Stay With Me does before a
    save (Bridge.onSave: "[Bridge] body hidden for save"), keeping her items,
    mode, pose and fight settings. Stay With Me would normally bring her back
    about a minute later; while hidden, that is held off.
    "Bring back companion" restores her where she was (Bridge.onPostSave);
    in follow mode she walks back to you.

    She stays hidden across save/load (the choice is kept on your character).
    Singleplayer only.

    Use it from the right-click menu, or a key set in Sandbox options
    (Stay With Me - Sleep Fix page, "Hide/bring back key").
]]

SWMSleepFix = SWMSleepFix or {}
local F = SWMSleepFix
local H = {}
F.hide = H

local MODDATA_KEY = "SWMSleepFix_hidden"

local function say(text) print("[SWMSleepFix] " .. tostring(text)) end

local function text(key, fallback)
    local s = nil
    pcall(function() s = getTextOrNull(key) end)
    if s == nil or s == "" then return fallback end
    return s
end

local function bridge()
    local B = rawget(_G, "Bridge")
    if type(B) ~= "table" then return nil end
    return B
end

local function multiplayer()
    local mp = false
    pcall(function() mp = isClient() == true or isServer() == true end)
    local B = bridge()
    if B ~= nil and B.mp == true then mp = true end
    return mp
end

function F.option(name, default)
    local v = nil
    pcall(function() v = SandboxVars.SWMSleepFix[name] end)
    if v == nil then return default end
    return v
end

local function owner()
    local p = nil
    pcall(function() p = getSpecificPlayer(0) end)
    return p
end

local function setWanted(on)
    local p = owner()
    if p == nil then return end
    pcall(function() p:getModData()[MODDATA_KEY] = on and true or nil end)
end

function H.wanted()
    local p = owner()
    local on = false
    pcall(function() on = p ~= nil and p:getModData()[MODDATA_KEY] == true end)
    return on
end

function H.companionOut()
    local B = bridge()
    if B == nil then return false end
    local out = false
    pcall(function() out = B.alive() == true and B.kind == "zombie" end)
    return out
end

function H.hidden()
    local B = bridge()
    return H.wanted() and B ~= nil and not H.companionOut()
end

-- Hold Stay With Me's automatic return while we keep her hidden.
local function holdReturn()
    local B = bridge()
    if B == nil or H.held then return end
    if type(B.onPostSave) ~= "function" then return end
    H.held = true
    local original = B.onPostSave
    H.originalPostSave = original
    B.onPostSave = function(...)
        if H.wanted() and not H.bringing then return end
        return original(...)
    end
end

function H.hideNow(why)
    if multiplayer() then say("hide: singleplayer only"); return false end
    local B = bridge()
    if B == nil then say("hide: Stay With Me not loaded"); return false end
    holdReturn()
    if not H.companionOut() then
        setWanted(true)
        say("hide: no companion body out (" .. tostring(why) .. ")")
        return false
    end
    local ok, err = pcall(B.onSave)
    if not ok then say("hide failed: " .. tostring(err)); return false end
    if H.companionOut() then
        say("hide: Stay With Me kept her out (busy: mourning, car or horse?)")
        return false
    end
    setWanted(true)
    say("companion hidden (" .. tostring(why) .. ")")
    return true
end

function H.bringBack(why)
    local B = bridge()
    if B == nil then return false end
    setWanted(false)
    if H.companionOut() then return true end
    if B.stash ~= nil then
        H.bringing = true
        local ok, err = pcall(B.onPostSave)
        H.bringing = false
        if not ok then say("bring back failed: " .. tostring(err)) end
    end
    -- No stash (hidden before a reload): Stay With Me spawns her near you by itself now.
    say("companion brought back (" .. tostring(why) .. ")")
    return true
end

function H.toggle(why)
    if H.wanted() then return H.bringBack(why) end
    return H.hideNow(why)
end

-- After a load she is spawned again by Stay With Me: hide her again if you
-- left her hidden.
local function tick()
    if not H.wanted() or multiplayer() then return end
    holdReturn()
    if H.companionOut() then
        H.rehideTicks = (H.rehideTicks or 0) + 1
        if H.rehideTicks >= 60 then
            H.rehideTicks = 0
            H.hideNow("kept hidden after load")
        end
    else
        H.rehideTicks = 0
    end
end

local function onMenu(playerNum, context, worldobjects, test)
    if test or context == nil or multiplayer() or bridge() == nil then return end
    if playerNum ~= 0 then return end
    if H.wanted() then
        context:addOption(text("IGUI_SWMSleepFix_BringBack", "Companion: bring back"), nil,
            function() H.bringBack("menu") end)
    elseif H.companionOut() then
        local o = context:addOption(text("IGUI_SWMSleepFix_Hide", "Companion: hide (sleep / fast-forward)"), nil,
            function() H.hideNow("menu") end)
        pcall(function()
            local tip = ISToolTip:new()
            tip:initialise()
            tip.description = text("IGUI_SWMSleepFix_Hide_tooltip",
                "Removes her body like a save does, so the game stops counting her as a zombie near you. Bring her back from this menu.")
            o.toolTip = tip
        end)
    end
end

local function onKey(key)
    local want = tonumber(F.option("HideKey", 0)) or 0
    if want == 0 or key ~= want then return end
    if multiplayer() or bridge() == nil then return end
    pcall(H.toggle, "key")
end

if Events ~= nil then
    if Events.OnTick ~= nil then Events.OnTick.Add(function() pcall(tick) end) end
    if Events.OnFillWorldObjectContextMenu ~= nil then
        Events.OnFillWorldObjectContextMenu.Add(function(...)
            local ok, err = pcall(onMenu, ...)
            if not ok then say("menu failed: " .. tostring(err)) end
        end)
    end
    if Events.OnKeyPressed ~= nil then Events.OnKeyPressed.Add(onKey) end
    if Events.OnGameStart ~= nil then
        Events.OnGameStart.Add(function() H.rehideTicks = 0 end)
    end
end
