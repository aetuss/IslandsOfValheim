# IslandsOfValheim

Valheim's ocean is mostly empty water. This mod fills it with around 130 islets: ruins, guards and treasure, large islets to settle, and a sea trader whose three-part tale leads to Valhalla and beneath the waves.

[![Join us on Discord](https://img.shields.io/badge/Discord-5865F2?style=for-the-badge&logo=discord&logoColor=white)](https://discord.gg/DmzA5TBFzJ)

| ![A large Meadows islet with standing stones, a hut and greydwarfs](https://raw.githubusercontent.com/aetuss/IslandsOfValheim/main/docs/screenshots/large-islet.jpg) | ![Sailing towards an islet at night, its fire burning on the cliff](https://raw.githubusercontent.com/aetuss/IslandsOfValheim/main/docs/screenshots/sailing-at-night.jpg) |
|---|---|
| ![The dark crag at the end of Part 1, blue fire on its pillars](https://raw.githubusercontent.com/aetuss/IslandsOfValheim/main/docs/screenshots/final-arena.jpg) | ![Sævar's harbour by day: the jetty, the path up to his house and the beacon tower](https://raw.githubusercontent.com/aetuss/IslandsOfValheim/main/docs/screenshots/sea-trader-harbour-day.jpg) |

## At a glance

- **Requires:** BepInEx and [Jötunn](https://thunderstore.io/c/valheim/p/ValheimModding/Jotunn/). Install the mod on the server and on every player's game.
- **Existing worlds:** yes. The islets a world is missing are added once; nothing already built is touched. Back up your world first: once the islets are in it, removing the mod isn't supported.
- **Looks:** the islets are built from the game's own pieces. The mod's items and bosses have models of their own, and the land boss fights have music of their own.
- **Works with:** [Expand World Size](https://thunderstore.io/c/valheim/p/JereKuusela/Expand_World_Size/) (the islets' rings grow with the world), [FarLands](https://thunderstore.io/c/valheim/p/Ivvty/FarLands/), [Path of Valheiman](https://thunderstore.io/c/valheim/p/treextr/PathOfValheiman/), [Star Level System](https://thunderstore.io/c/valheim/p/MidnightMods/StarLevelSystem/) and [ValheimRAFT](https://thunderstore.io/c/valheim/p/zolantris/ValheimRAFT/). See Compatibility below. Other mods that change world generation aren't tested.
- **The tale:** optional; the islets work without it. To begin, find Sævar's harbour and talk to him. It's on an islet 2200-5800 m from the world centre, and a white anchor marks it on the map once someone has come near.
- **Bugs and help:** on [our Discord](https://discord.gg/DmzA5TBFzJ), or in [GitHub issues](https://github.com/aetuss/IslandsOfValheim/issues).

## What it adds

- **Islets** in the open sea, away from the coasts, tougher the further you sail from the world centre. Ruins or a vanilla structure on top, often a tower or graves on the cliff, sometimes an old jetty or a wrecked ship on the shore, and berries, mushrooms, flint and branches to pick up.
- **Guards** that show up when you come close, once: killed guards don't come back.
- **Treasure.** One chest per islet, and on some a hidden hoard. A chest sometimes holds a **sea vegvisir shard**: use it (right-click in your inventory) and it marks the closest islet that still has its treasure, in the waters you're in or in tougher ones. If there's none left, the shard isn't used up.
- **Signs from the sea.** Gulls circle over every islet by day, and a fire burns on its cliff at night, so you can spot one from your boat.
- **Old beacons** on about one islet in three: light one to mark the islets around it on your map; light enough of one kind and those waters become *kept waters*, safer for your ship (see below).
- **Fishing grounds** around many islets and every large one (see below).
- **Large islets**, three of each kind, each of its own design, some guarded, some peaceful. Their ground is vanilla terrain: dig, level and farm on it.
- **Sævar's harbour.** Sævar, the last of the Brim Folk who built the islet ruins, sells goods for sailors and tells a three-part tale. A statue there takes offerings to Njörðr.

Each kind of islet lies in its own ring around the world centre. This page calls those rings the Meadows waters, the Swamp waters, and so on.

| Islet | Distance from the centre | Guards |
|---|---|---|
| Meadows | 300-2200 m | Greydwarfs, a Greydwarf Shaman |
| Swamp | 2200-4000 m | Draugr, a Draugr archer, a Draugr Elite |
| Plains | 4000-5800 m | Fulings, a Fuling archer and shaman |
| Mistlands | 5800-7500 m | Seekers, a Seeker Brute |
| Dvergr outpost | 5800-7500 m, about one Mistlands-ring islet in four | Dvergr rogues and a fire, an ice and a support mage, neutral until provoked |
| Ashlands | 7500 m and further, southern half of the world | Charred warriors, an archer and a mage |
| Deep North | 7500 m and further, northern half of the world | A Deep North skeleton, Ulvs, a Cultist, a Fenring |

| ![A Swamp islet in the rain, its ruined tower lit green, a draugr among the trees](https://raw.githubusercontent.com/aetuss/IslandsOfValheim/main/docs/screenshots/swamp-islet.jpg) | ![An Ashlands islet in the red haze, dead trees among the rocks](https://raw.githubusercontent.com/aetuss/IslandsOfValheim/main/docs/screenshots/ashlands-islet.jpg) |
|---|---|

<details>
<summary>What the chests hold</summary>

Each chest picks a few different things from its kind's list, coins most often. A hidden hoard has one more thing and bigger stacks, and a large islet's chest more still, the further out in its ring it is.

| Islet | Loot |
|---|---|
| Meadows | coins, amber, amber pearls, rubies, honey, leather scraps, a minor healing mead, fire and flint arrows |
| Swamp | coins, iron scrap, chain, withered bones, guck, bloodbags, turnip seeds, a poison resistance mead, iron arrows |
| Plains | coins, black metal scrap, silver necklaces, barley, flax, tar, a frost resistance mead, needle and obsidian arrows |
| Mistlands | coins, soft tissue, black marble, black cores, royal jelly, carapace, giant blood sacks, a minor eitr mead, carapace arrows |
| Dvergr outpost | coins, black cores, dvergr extractors, lanterns, soft tissue, iron, copper, black metal, eitr, wisps, yggdrasil wood |
| Ashlands | coins, flametal ore, grausten, gemstones, molten cores, sulfur, blackwood, asksvin hide, a medium healing mead, charred arrows |
| Deep North | coins, frostwood, ice, frost cores, crystal, silver, freeze glands, wolf pelts, obsidian, a frost resistance mead, frost arrows |

</details>

Each kind has its biome's ground and plants. Every kind comes in four shapes, and towers, wrecks and jetties appear on some islets and not on others, so no two look quite the same.

About one islet in four has a **creature nest** instead of a ruin (a Greydwarf nest, a Swamp bone pile, Seeker eggs, Charred twitcher nests): break it before it sends more. About one in eight hides a **hoard**: a second, richer chest tucked between rocks on the slope (it isn't buried, look around). Some have a runestone. Like vanilla ruins, the walls can be broken for stone and wood.

## Old beacons and kept waters

About one islet in three has a broken beacon tower up by the cliff, with a cold brazier on top. Use the brazier and pay its fuel (shown when you look at it) to light it. Once lit, a beacon burns for good, for everyone: its light marks every islet within about 700 m on your map and clears the fog around it, and lighting it draws a small wave of creatures, once.

**Kept waters.** Light enough beacons of one kind and those waters are kept, for everyone in the world. Every islet of that kind is marked on your map, and your ship takes half damage while it sails there. Each beacon tells you how many burn and how many are needed; a compendium page shows it for all waters.

<details>
<summary>What lighting a beacon costs</summary>

| Islet | Fuel | Who saw the light |
|---|---|---|
| Meadows | 10 wood and 5 resin | Necks climb out of the sea |
| Swamp | a surtling core and 5 coal | Draugr climb out of the sea |
| Plains | 2 surtling cores and 10 coal | Deathsquitos fly in, Fulings come ashore |
| Mistlands | a black core, or 3 surtling cores | Ticks drop in, Seekers come ashore |
| Dvergr outpost | a dvergr lantern, or 2 black cores | Seekers come ashore, and the dvergr fight them with you |
| Ashlands | a molten core, or 5 surtling cores | Voltures fly in, Charred come ashore |
| Deep North | 10 frostwood and 2 surtling cores | Ulvs and a Cultist come ashore |

</details>

## Fishing grounds

Many islets, and every large islet, have more fish in the shallow water around them than the open sea has. A ripple on the water now and then shows where one is. They're vanilla fish and take their usual bait, but here they bite more readily and tire you less on the line. The further out you go, the rarer the fish and the more stars they have. A ground holds up to ten fish and puts one back every minute and a half. Now and then your hook brings up a sodden pouch instead of a fish, with some coins and a small piece of the islet's treasure, and very rarely a sea vegvisir shard.

![Fishing from a Meadows islet at sunset](https://raw.githubusercontent.com/aetuss/IslandsOfValheim/main/docs/screenshots/fishing-ground.jpg)

<details>
<summary>Which fish, where</summary>

| Islet | Fish | Levels |
|---|---|---|
| Meadows | perch, sometimes pike | 1-2 |
| Swamp | giant herring, trollfish, pike | 1-2 |
| Plains | grouper, tuna, trollfish | 1-3 |
| Mistlands and dvergr outposts | anglerfish, pufferfish, coral cod | 1-3 |
| Ashlands | magmafish, pufferfish, coral cod | 2-4 |
| Deep North | northern salmon, pufferfish, coral cod | 2-4 |

</details>

## Large islets

Each kind also has three much bigger islets per world (`LargeIsletsPerKind`), three to four times the size of a normal one, in the same ring as its small ones. Each kind comes in three designs, and with the default setting a world gets each of them once. Some hold a vanilla dungeon or stronghold, with a starred guardian, a few of the kind's creatures and a chest of their own; some are peaceful, left to the animals and to what the people who lived there left behind.

Their animals come back: when only a few are left, a new one appears every few minutes, though not near a player's base. Some can be tamed. The further out in its ring a large islet is, the tougher it gets, and the richer its chest.

You may build on a large islet and settle there: the hoe, the pickaxe and the cultivator work on its ground, and crops grow there.

## Dvergr outposts

Some islets in the Mistlands ring aren't ruins: dvergr live there. Like the dvergr camps on land, they leave you alone as long as you leave them alone, so you can land, look around and sail on in peace. Or raid them: hitting a dvergr, breaking anything of theirs, taking the stein or lantern off their table or the black core from its stand, or opening their chest turns the whole outpost against you. Their chest is worth it, and so is the black core. Now and then you arrive in the middle of a fight: Seekers have come ashore and the dvergr are fighting them.

## The sea trader

Somewhere in the Swamp or Plains waters there's one peaceful islet with a harbour, the last one kept by the Brim Folk, the seafaring people who built the islet ruins: a plank house on the stone floor of their old harbour hall, a campfire with benches, a fisher's corner, a jetty with a moored karve, a statue of one of their captains beside the path and, on the ridge, a beacon tower whose fire is never out. Sævar, the last of them, stands at his counter; he looks like one of the shadows of the Deep North. His seal Bára lies by the campfire (you can pet her). No creatures come near, and as at Haldor's, you can't build there.

As with Haldor, the game picks several possible spots for his harbour, and the first one somebody comes near is the one that's built; from then on a white anchor marks it on everyone's map. He sells for coins and buys nothing, and more of his goods show up as the world's bosses fall.

<details>
<summary>His goods</summary>

| When | Goods |
|---|---|
| From the start | Sea vegvisir shard, Ancient Lure (bait for the islet fishing grounds: their fish take it readily and are often a star better; fish anywhere else ignore it), Seafarer's Cape |
| After Bonemass | Caulking Kit (use it on board to repair your ship at sea, no workbench needed), Captain's Hat, Salted Fish |
| After Moder | Seafarer's Vest, Deckhand's Trousers, Storm Mead, Seafarer's Hardtack |
| After Yagluth | Rán's Blessing |

**The Seafarer set** is a travel set, not a combat one: middling armour, and each piece helps at sea.

| Piece | Armour | Effect |
|---|---|---|
| Captain's Hat | 6 | Fishing +10 |
| Seafarer's Vest | 10 | Swimming uses 25% less stamina |
| Deckhand's Trousers | 10 | Being wet wears off twice as fast |
| Seafarer's Cape | 1 | Keeps the night chill and the cold of rain off you (not freezing cold) |
| All four: Child of the Sea | | You never get wet, and you swim 25% faster |

**Meads and food**, mid-strength so they don't replace a good cooked meal:

- Storm Mead (10 minutes): rain and spray don't soak you, and the cold doesn't reach you (not freezing cold).
- Rán's Blessing (10 minutes): you swim 40% faster and use 40% less stamina swimming.
- Salted Fish: 25 health, 50 stamina, lasts 40 minutes.
- Seafarer's Hardtack: 35 health, 35 stamina, lasts an hour.

</details>

### Njörðr's offering

At the captain's statue in Sævar's harbour you can offer Njörðr, the god of the sea, a fish with a star or more. His boon depends on the fish: perch, pike, trollfish and giant herring bring his wind at your back while you sail; tuna, grouper, coral cod and anglerfish calm the serpents (they deal half damage to you, and the restless sea sends none); any other fish makes the fishing grounds give up sodden pouches three times as often. Use the statue and it takes the fish with the most stars you carry, or use a fish from your hotbar on it to choose which. A one-star fish's boon lasts half an hour, and more stars last longer. You can hold one boon at a time.

## The tale

The tale comes in three parts, each beginning where the last one ended. It belongs to the world, not to one player: whoever takes a step, everyone hears the rest. Its pages gather in your compendium, a folder for each part.

### Part 1: Sævar's tale

Sævar tells the story of his people, the Brim Folk, and of what the sea gave them, one step at a time. Talk to him and he gives you a torn map; use it (right-click) and it marks roughly where it leads. Go there, do what has to be done, and come back to him for the next page of the tale and the next map. A map lost before you read it, or whose mark you deleted, can be had from him again. Each step takes you further out to sea, from the Meadows waters to the Deep North's, with bosses of its own on the way, and each step you finish adds to his goods.

While you carry a fragment of what the Brim Folk found, the sea turns against you: a storm over you wherever you go, and serpents that come looking (the `RestlessSea` setting can soften it). Fragments can't go through portals.

<details>
<summary>Spoilers: the seven steps and their goods</summary>

The old Brim harbour in the Meadows waters, Ketill's islet in the Swamp waters, Sigrún's islet in the Plains waters, Ormr's islet in the Mistlands waters, a dvergr outpost that keeps something it shouldn't, a shore in the Ashlands waters where it all began, and at last a dark crag in the Deep North waters: a hidden cove, then three hollows one above the other, each with a keeper between you and the last fragment, and ice across the way up until the keeper below it falls. Some fragments are guarded, some are hidden, one has to be fished out of the sea, and one belongs to the dvergr, who won't like you taking it.

| After | Goods |
|---|---|
| The old harbour | Brim Oil: lights any old beacon |
| Ketill | Storm Glass (10 minutes): the sea leaves you be, even while you carry a fragment |
| Sigrún | Gull Feather (5 minutes): the wind is always at your back while you sail |
| Ormr | Brim Harpoon: an Abyssal Harpoon that hits 30% harder |
| The dvergr | Serpent Charm (10 minutes): serpents deal half damage to you, and the restless sea sends none |
| The Ashlands shore | Ash-sea Tar (10 minutes): the burning sea doesn't harm the ship you're on |
| The end of the tale | (not sold) Heart of the Sea, a trinket: you swim 30% faster and use 30% less stamina swimming, and serpents deal half damage to you |

</details>

<details>
<summary>Spoilers: Part 1's bosses</summary>

Four of the tale's foes are bosses of their own, each with its own body, words, music and fight in stages as its health runs down. They're made of the game's own creatures, but each now has a body of its own: no one should recognise those creatures in them. Each drops only its piece of the tale. A parry still works on them, but doesn't stagger them. The three keepers on the dark crag are a family, and their music shares one tune.

| Boss | Where | Fight |
|---|---|---|
| Ketill | Swamp waters | A drowned captain. Heavy blows that throw you back, cuts that poison; his dead crew rises around him, and at the end the sky darkens and lightning falls where you stand (a mist marks the spot first). |
| Grímr | Deep North waters | The first keeper. Ice bursts from the ground at his feet and stiffens you; he raises a frost shield twice, and in his rage every blow chills. |
| Ormr | Deep North waters (not on his own islet) | The second keeper. He goes into a mist and comes out behind you, his crew's shades fight for him, and at the end the curse feeds him: what he deals you heals him. |
| Hafdís | Deep North waters | The last keeper. Her feathers rain down where you're heading (a gold light marks the spot), the sea drags you to her, her claws reach whoever stands under her, and at the end she calls the storm. |

</details>

### Part 2: Valhalla

Once Part 1 has ended, the tale goes on in Valhalla: Bragi's saga, a cook, einherjar bouts in the ring, valkyries, the dwarf smiths Eitri and Brokkr, the golden tree Glasir, and tasks that bring Sævar's people home.

| ![Valhalla: standing stones, blue fires, and a torch-lit path from the glowing gate](https://raw.githubusercontent.com/aetuss/IslandsOfValheim/main/docs/screenshots/valhalla.jpg) | ![The Brim Folk's village, their spirits by the fire](https://raw.githubusercontent.com/aetuss/IslandsOfValheim/main/docs/screenshots/brim-village.jpg) |
|---|---|

<details>
<summary>Spoilers: Brokkr's armour</summary>

Brokkr, one of the dwarf smiths, sells two armour sets. Each piece gives armour alone. The set's bonus comes only with all four pieces worn, and its saving bonus works once every 15 minutes of play (twice a game day). It doesn't work in boss fights or anywhere in Valhalla.

| Set | When | Pieces (armour) | All four |
|---|---|---|---|
| Einherjar (heavy, a little slower) | once Starkaðr has been beaten | Einherjar Helm (40), Hauberk (45), Greaves (35), Cloak (15): 750, 1250, 1000 and 500 coins | A killing blow leaves you standing and a golden light heals you; your block is a quarter stronger. |
| Raven (light) | once Odin has blessed you (each player's own) | Raven Hood (30), Jerkin (40), Leggings (30), Cloak (10): 500, 1000, 750 and 250 coins | When you're badly hurt, Huginn and Muninn strike your foes for six seconds, and for those six seconds your foes lose you; you're quieter while sneaking and hit a quarter harder. |

</details>

### Part 3: Rán's Price

The third and last part takes you out to sea and below it: a new boss fight, new people, places and goods, and a choice at the end whose outcome you'll see in the world. It begins once the Valhalla part has ended.

![The sea floor, the drowned among the weeds](https://raw.githubusercontent.com/aetuss/IslandsOfValheim/main/docs/screenshots/sea-floor.jpg)

## New worlds and existing worlds

Valheim decides where locations go when a world is created, and only builds them when someone first comes near.

- **New world:** islets are there from the start.
- **Existing world:** the server (or the host, or you in single player) adds the missing islets once, about ten seconds after the world loads, including Sævar's harbour and the islets of his tale. Most go where nobody has sailed yet and appear when someone gets there. If a ring has no unsailed sea left, a few are built in ocean you've already sailed, well away from anything players built. Nothing already there is touched. The log lists what was added; `PlaceInExistingWorlds` turns the pass off and `iov_placeislets` runs it again. The tale's later parts make their own places when they begin; there's nothing for you to do.

## Multiplayer

Install it on the server and on every player's game: the islets are part of the world, and everyone needs the mod to see them. Jötunn checks that everyone has the same version, so the server and all players update together, and the server's gameplay settings are everyone's.

It's made to work on multiplayer and dedicated servers, but it's mostly tested in single player. If something seems off when playing together, please report it on GitHub.

## Configuration

**World generation** (used when locations are generated: a new world, `genloc`, or the existing-world pass):

- `MeadowsIslets`, `SwampIslets`, `PlainsIslets`, `MistlandsIslets`, `DvergrIslets`, `AshlandsIslets`, `DeepNorthIslets` (20, 25, 25, 25, 8, 15, 15): how many islets of each kind the game tries to place. 0 turns a kind off.
- `LargeIsletsPerKind` (3): how many large islets of each kind. 0 turns them off.
- `SeaTraderIslets` (6): how many possible spots for Sævar's harbour (only the first one somebody comes near is built). 0 turns him off.
- `PlaceInExistingWorlds` (on): adds the missing islets to a world once.
- `GroundStyle` (`Terrain`): how the islet ground looks, `Terrain` or `Rock`. Needs a restart.

**Gameplay** (the server's values are everyone's; only an admin can change them in game):

- `RestlessSea` (`Full`): while you carry a fragment of the tale, `Full` brings a storm and serpents, `StormOnly` the storm alone, `Off` neither.
- `RestlessSeaSerpentMinutes` (2): how often, with `Full`, the sea may send a serpent after you.
- `ChestLootMultiplier` (1): multiplies the stack sizes in islet chests, on islets nobody has reached yet.
- `StoryBossHealth` (1): multiplies the health of the tale's six bosses. What other mods add goes on top of it.
- `StoryBossDamage` (1): multiplies how hard they hit.
- `DuelHealth` (1) and `DuelDamage` (1): the same for those you duel in Valhalla's ring.

**Display and other mods:**

- `IsletsFromAfar` (on, the server's): an islet's ground loads as far out as its trees, so from afar they don't stand on the open sea. Off: the ground comes only close up, a little lighter on a slow computer.
- `FarLandsIslets` (on, each player's own): with FarLands, our islets' ground is shown in its far land too.
- `PathOfValheimanBosses` (on, the server's): with Path of Valheiman, the tale's bosses grow stronger by its difficulty, each as a boss of its own part of the world, and those you duel in Valhalla's ring by the strongest boss beaten. Either way they drop none of its loot. Restart the game after changing it.
- `StarLevelSystemBosses` (on, the server's): with Star Level System, the tale's bosses take its boss modifiers. Only shown with that mod installed.
- `ValheimRaftBoats` (on, the server's): with ValheimRAFT, its boats count as ships at sea. Only shown with that mod installed.

**Debug:** `DebugLog` (off) writes how the islets were built and where they are to the BepInEx log.

<details>
<summary>Console commands</summary>

- `iov_info`: how many islets of each kind this world has, how many of their beacons burn, and how far the closest ones are (host or single player).
- `iov_goto [kind]` (needs `devcommands`): teleports you to the closest islet nobody has been to yet, for example `iov_goto swamp`, `iov_goto dvergr` or `iov_goto deepnorth`. `iov_goto trader` takes you to Sævar's harbour, `iov_goto story1` to `iov_goto story7` to the islets of his tale, `iov_goto large_meadows` (`large_swamp`, `large_plains`, `large_mistlands`, `large_dvergr`, `large_ashlands`, `large_deepnorth`) to a large islet.
- `iov_placeislets` (needs `devcommands`, host or single player): adds the islets this world is missing now.
- `iov_light` (needs `devcommands`): shows the light from the end of Sævar's tale in front of you, without spoiling the tale.

</details>

## FAQ

**I sailed out and see no islets.** They're in the open sea, away from the coasts. On the host or in single player, `iov_info` shows how many the world has and where the closest are. In an existing world they're added about ten seconds after it loads; the log says how many.

**Where is Sævar?** On one islet in the Swamp or Plains waters, 2200-5800 m from the world centre, marked with a white anchor once someone has come near it. Its beacon tower's fire never goes out, so look for it at night.

**I lost a map or a fragment.** Whoever gave you a map gives it again, if you lost it before reading it or deleted its mark. A lost fragment can be had again from Sævar.

**From afar, an islet's trees stand on the open sea.** Fixed in 2.4.0: an islet's ground now loads as far out as its trees. With FarLands, update to 2.4.3 and keep `FarLandsIslets` on.

**Can I remove the mod?** The islets are part of your world, so removing the mod from a world that has them isn't supported. Back up your world first.

## Compatibility

- [Expand World Size](https://thunderstore.io/c/valheim/p/JereKuusela/Expand_World_Size/): supported. The distances on this page are for a vanilla-sized world; with Expand World Size the rings grow with the world radius, so a Meadows islet is still near the centre and Ashlands islets are still far out. The outer ring is split by a line running east-west through the world centre, the same way the game divides the Deep North from the Ashlands, so that stays true in any world size.
- [Riverheim](https://thunderstore.io/c/valheim/p/Gurebu/Riverheim/): tried in a new Riverheim world, with no problems seen. Riverheim itself needs a new world.
- [FarLands](https://thunderstore.io/c/valheim/p/Ivvty/FarLands/): supported. Our islets' ground is given to its far land, so their trees don't stand on the sea from afar. On a server, the server tells each player where the islets are (`FarLandsIslets`).
- [Path of Valheiman](https://thunderstore.io/c/valheim/p/treextr/PathOfValheiman/): supported. The tale's bosses grow stronger by its difficulty unless `PathOfValheimanBosses` is off, and drop none of its loot, only their piece of the tale. Those you duel in Valhalla's ring grow by its difficulty too, but take none of its ranks or gifts. The Brim hearth's longer rest goes on top of its rest.
- [Star Level System](https://thunderstore.io/c/valheim/p/MidnightMods/StarLevelSystem/): supported. The tale's bosses take its boss modifiers unless `StarLevelSystemBosses` is off. Either way they keep their own health and loot, only their piece of the tale. Valhalla's duellists are always left alone. Our islets are kept from its Location Reset.
- [ValheimRAFT](https://thunderstore.io/c/valheim/p/zolantris/ValheimRAFT/): supported. Its boats count as ships at sea: Kólga comes to them, and neither she nor Hafgufa can break them apart (`ValheimRaftBoats`). The tale's boons for a ship, the caulking kit and the mending drowned, work only on the game's own ships.
- [Seasons](https://thunderstore.io/c/valheim/p/shudnal/Seasons/): works with it. While it keeps the sea frozen in winter no ship sails, so Kólga and her whirlpool wait for the thaw, and the game tells you so. The islets can be reached on foot over the ice meanwhile.
- [Dive In](https://thunderstore.io/c/valheim/p/sighsorry/Dive_In/): works with it.
- [ServerSideMap](https://thunderstore.io/c/valheim/p/Mydayyy/ServerSideMap/): works with it. If you share your saved pins with it (`/convertpins`), the islets and places of the tale you've marked show for everyone.
- RuneheimUI and ImmersiveTrader: the tale's folders in the compendium open with either.
- Other mods that add locations to the sea or change world generation, change creature levels or loot, or change the trader's window: not tested. If one doesn't get along with this mod, please report it.

## Translations

The mod comes in English and Turkish, and follows the game's language. To change a text, or to add a language, put a file of your own in `BepInEx/config/IslandsOfValheim/Translations/<Language>/` (for example `BepInEx/config/IslandsOfValheim/Translations/Turkish/MyTexts.json`) with only the keys you want, in the format of the mod's own `Translations/<Language>/IslandsOfValheim.json`. Files there win over the mod's own, and an update doesn't touch them. The language folder is named like the game's languages (English, Turkish, German, French...).

## Feedback and bug reports

Found a bug or have an idea? Post it on [our Discord](https://discord.gg/DmzA5TBFzJ), in #bug-reports or #suggestions, or open an issue on [GitHub](https://github.com/aetuss/IslandsOfValheim/issues). Turn on `DebugLog`, play until it happens, and attach `BepInEx/LogOutput.log` (in your mod manager's profile folder) before you start the game again.

Stuck in the tale, or did one of its steps not work the way it should? Ask in #help on Discord.

## Thanks

The idea of raising the large islets out of the game's own terrain came from Shuiei's [Valheim World Editor](https://github.com/Shuiei/valheim-world-editor) (MIT licence). None of its code is used.

## Made with AI

This mod was made with the help of AI: Claude, an AI model by Anthropic, was used to write its code and texts and to make its models and music, all in code.

## License

MIT. See [LICENSE](https://github.com/aetuss/IslandsOfValheim/blob/main/LICENSE) on GitHub.
