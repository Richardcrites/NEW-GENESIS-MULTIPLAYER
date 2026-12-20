Coin of the Realm 1.4.0 - book money for Realm of Thrones

Denars become the coin of the Seven Kingdoms:
  8 copper pennies = 1 copper star
  7 stars          = 1 silver stag
  7 stags          = 1 silver moon
  30 moons         = 1 gold dragon (210 stags)

Each of the game's coins is a silver stag. Any sum of 210 or more is told in dragons and stags,
so 2,310 reads as 11 gold dragons and 1,000 as 4 dragons and 160 stags. The game's coin picture
becomes a stag, and dragons, moons and stars get their own pictures.

Settings (Mod Options, or coin.json in this folder):
  A coin is a copper star   - each coin is a star instead, so everything is seven times dearer
  Count in dragons from     - the smallest sum shown in dragons (default 210)
  Count silver moons too    - adds moons between dragons and stags
  Coin pictures in text     - off: the coins are named in words
  Replace the game's coin picture
  Say coin, not denars
  Book prices for gear, and how hard armour, weapons and horses are cut (see below)

BOOK PRICES
In The Hedge Knight a palfrey sells for 750 stags and a plain, complete suit of steel armour
costs about 800. The game charges ten to a hundred times that for armour and weapons, so gear
above a line is cut on a curve; cheap gear is unchanged and the dearest is cut most:
  armour   a 30,000 coat of plate -> about 980 stags (4 dragons); the dearest about 2,000
  weapons  a 3,000 sword -> about 460; a 60,000 one -> about 1,780
  horses   riding horses unchanged; a 4,000 war horse -> about 2,600
Prices are changed where things are bought and sold; the game's own item values are untouched.
Valyrian steel is never cut. Loot sells for less too, so early money is harder to come by.

FOOD, DRINK AND GOODS (prices.txt in this folder - edit it freely)
One game unit of food feeds twenty men for a day. A loaf is a penny or two, so a unit of plain
food is a stag or two - against a soldier's pay of a stag or two a day. Book prices per unit:
  bread 1.5, grain 1, fish 1.5, roots and beans 1, cheese/butter/meat 3, pie 4,
  oranges and lemons 2.5, any other food 2
  a cask: ale 3, mead 5, wine 12, Dornish red 40, Arbor gold 120
  salt 4, spice 25, pepper 30, saffron 80; linen 10, silk and Myrish lace 40, fur 20
  a cow 10, a pig 5, a sheep 3; anything else for sale a tenth of the game's price
The town's supply and demand still move these up or down: Starfall short of bread asks more.
Only what changes hands is changed - the game's own markets work as before.
Valyrian steel and dragon eggs keep the game's price.

PAY AND INCOME (Mod Options, "4. Book pay")
Westeros pays on the old scale its coins come from: a levy a few pennies a day, a
man-at-arms a stag or two, a knight a handful. The game pays two to three times that.
  Troop wages      x0.4  (a party the game pays 250 a day costs 100 stags; garrisons too)
  Hiring troops    x0.4
  Upgrading troops x0.4
  Clan income      x0.4  (taxes, tariffs, workshops, caravans, mercenary pay, kingdom purse)
Wages and income are cut alike, so every lord - you too - keeps the same size of host, while
gear and goods cost far less against his purse. Lower income alone and armies shrink.
Each cut shows as a "Coin of the Realm (book pay)" line in the game's tooltips. Ransoms are
not changed.

Changes in Mod Options apply at once; edits to prices.txt when a save loads. coin.log lists
gear before and after, and every good with its category, its price before and after and the
rule it got - send it if a price looks wrong.

Numbers the game shows without the coin picture (the gold on the map bar, for one) stay a count of stags.
Something not converting, or a picture missing? Send coin.log from this folder.
Needs Harmony; MCM is optional.
