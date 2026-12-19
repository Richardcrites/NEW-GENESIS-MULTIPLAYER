Westeros Trades 1.0.1 - tradesfolk in the towns and castles of Westeros, in 3D, each with their own goods.
Needs nothing but the game and Realm of Thrones; AI Influence (optional) lets you talk with them; MCM for settings.
(1.0.1: asking a trader through AI Influence to show their wares now opens them - it waited for the map to tick.)

SHOPS
  In every town of Westeros three of the house doors become shops - the door bears the shop's name (Tailor's
  Shop, Armourer's Shop, Spice Shop...) and the trader is inside. In King's Landing one of them is Tobho Mott's.
  (While you're in town only - nothing is written into your save. A door another mod or quest has taken is left
  to it, and that trader stands in the square instead.)

THE SQUARE
  The rest stand in the town square: horse trader, smith, fletcher, baker, butcher, tanner - a fishmonger in a
  port, a furrier in the North, a vintner and spices in Dorne and the Reach, goldsmiths and booksellers in the
  great cities. Mikken is Winterfell's smith; Donal Noye keeps the forge at Castle Black.
  Castles: a smith and a stablemaster in the yard.

TRADING
  Walk up to one and press Y (MCM: Trade key) to see their wares. Each trader has their own goods - a horse
  trader really has horses (and saddles), a fletcher bows and arrows - and their own purse to buy what you sell.
  Prices are the town's own. They restock every week, keeping half of what's left. Regional goods come first:
  sand steeds in Dorne, Northern furs and steel in the North.

TALKING (AI Influence)
  Talk to them as to anyone. They know their name, their trade, where they work and what they have today - and
  if you ask to see their wares, they can set them out for you.

YOUR OWN TOWNS AND TRADES
  Modules/WesterosTrades/traders.txt says who trades where and what each trade sells - edit it freely. Westeros
  only for now (no Essos).

Settings: MCM - Westeros Trades. Log: Modules/WesterosTrades/westeros_trades.log.
Safe to add mid-save.

1.0.2
  * "show_wares" written in the wrong form by the AI (as a key of its own, the name once) still opens the trade,
    as long as it was offered to that trader this turn. The model is shown the exact form each turn. Fixes are
    logged in westeros_trades.log ("mender: ...").
