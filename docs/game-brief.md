# Game brief: "Night Haul" (working title)

v1.0, approved 23 Dec 2026. The five open questions in section 9 are now decided.
✅ **Decided**: you chose it · 💡 **Proposed**: I filled it in and it needs your OK

## 1. The game

This is a first-person co-op horror game for iPhone and Android. Up to 4 friends sneak into a dark house, grab valuable items and carry them out to the van for one team score. Ghosts keep appearing. If a ghost touches you, you die and watch the rest of the round. You can hurt your friends, but the team gains nothing from it.

**One round:**
1. Someone makes a room and shares a code, and up to 3 friends join. Room codes only; no strangers in version 1. ✅
2. Everyone starts at the van with a points target and a timer. 💡
3. Players carry items to the van while more and more ghosts hunt them, and they hide to survive. ✅
4. Anyone a ghost touches dies and spectates ✅. Whatever they carried drops. 💡
5. The round ends when the living players leave in the van, when time runs out, or when everyone is dead. Then a result screen shows the score and who died to what. 💡

**If everyone dies:** the round ends at once. Items already delivered still count, but the round is marked **Failed** ✅.

## 2. Core rules

A **ghost** is a monster. A **spectator** is a dead player.

| Rule | Status |
|---|---|
| A house to rob; max 4 players; items give points to one shared team score | ✅ |
| Points count only when an item reaches the van (the "extraction point") | 💡 |
| Carry one item at a time. Tap to grab, tap to drop. Heavy items slow you down. | 💡 |
| Lots of ghosts hunt the players; one touch kills instantly once she is chasing you | ✅ / 💡 |
| More ghosts over time, at most 6 at once so cheap phones keep up | 💡 |
| Hiding (closets, under beds) avoids ghosts | ✅ |
| Ghosts notice sight and noise: running, a lit flashlight, dropped items | 💡 |
| Players can hurt and kill teammates and gain nothing from it | ✅ |
| Players hurt each other only by shoving and throwing items. No guns. | ✅ |
| Players can't fight ghosts: they can only hide, run or distract them (for example by throwing an item to make noise) | ✅ |
| 100 health, which only matters for friendly fire | 💡 |
| Dead players spectate ✅ and can't touch anything 💡 | ✅ / 💡 |

## 3. Touch controls (💡)

- **Left thumb moves.** A joystick appears where your thumb lands. Push it to the edge to run, which is loud.
- **Right thumb looks.** Drag on the right half of the screen. You can change the sensitivity.
- **Buttons on the right:**
  - A context button that shows **Grab**, **Drop**, **Hide** or **Deliver** when you aim at something.
  - **Crouch** and **Flashlight**.
  - **Shove**, which becomes **Throw** while you carry something.
- **Carrying while moving and looking:** Grab is a toggle, and the item hangs in front of you, so both thumbs stay free. Aiming is forgiving: whatever is near the screen centre lights up.
- **Voice:** the mic is open by default, with a push-to-talk option and mute. Dead players hear each other; living players can't hear them. ✅

## 4. Technical approach

- **Engine:** Unity, one C# project for both stores ✅. I propose Unity 6 with its lightweight renderer (URP) 💡.
- **Multiplayer:** Photon ✅, specifically **Fusion 2 in "Shared Mode"** 💡. **This changes my earlier idea of one player's phone as host.**
  - **Why host mode is risky:** Photon's docs say that when the host leaves, everyone is disconnected. Host migration is off by default and brings back only the last saved snapshot. iOS can't keep the connection while the app is in the background, and Photon drops a paused client after about 10 seconds by default.
  - **How Shared Mode helps:** there is no single server phone. One phone is the **master client**. If it leaves, Photon gives that job to another phone automatically.
  - **Weak spot:** if the master client is only *backgrounded* (a phone call), hand-over waits until Photon drops it. Ghosts, timer and score could freeze for about 10 seconds. Shared Mode is also easier to cheat in, which barely matters in co-op with friends.
- **Who controls what:**
  - Your phone controls your player: movement, look direction, health. When a ghost or teammate hits you, your own phone applies the damage or death.
  - The phone carrying an item controls that item.
  - The master client controls the ghosts, the timer, the score and the end of the round. Ghosts are set as "master client objects", so they move to the new master. Items are set to survive their carrier leaving.
- **Synced:** players, items, ghosts and the round state. Sounds, effects and lighting run on each phone.
- **Voice:** Vivox ✅ runs on its own connection, next to Photon. Each room gets one positional channel, so voices fade with distance (proximity voice 💡). Spectators get a separate channel: they hear each other, and the living can't hear them ✅.
- **Cheap Android 💡:** 30 fps on one named budget test phone, using small dark rooms, baked lighting, at most 6 ghosts and quality settings.

## 5. Prototype scope (💡)

**In:** 1 house, 4 players, 1 ghost type (up to 6 at once), about 10 items, carrying, delivery at the van, friendly fire (shove and throw), death and spectating, room codes, proximity voice, a result screen. Art is placeholder.
**Out:** shop or upgrades, more houses or ghost types, strangers, accounts, saved progress, payments, store release.

**It works when:**
1. 4 real phones (at least 1 iPhone and 1 Android) join by code and finish 5 rounds in a row without crashing.
2. All phones show the same final score.
3. The master client phone quits mid-round while carrying an item. Ghosts move again within 5 seconds, someone else can pick up the item, and the other 3 finish.
4. The master client phone goes to the background for 30 seconds. Ghosts move again within about 15 seconds, and the others finish.
5. Proximity voice works between iPhone and Android and fades with distance.
6. The budget Android holds 30 fps with 4 players and 6 ghosts for a 15-minute round.
7. 3 first-time testers carry an item to the van while moving and looking, with no help after round 1.

## 6. Milestones after the prototype (💡, in order)

1. **Fun check** with friends: keep, change or cut.
2. **Original look and sound:** art, monsters and sounds, and one finished house.
3. **More game:** more ghost types, a second house, upgrades.
4. **Safety and store prep:** report, block and mute; a contact page; a privacy policy; age-rating forms; crash reports.
5. **Closed tests:** TestFlight and a Google Play closed test. A new personal Play account needs **12 testers opted in for 14 days in a row** before it can publish.
6. **Soft launch** in a few countries.
7. **Full launch**, then updates.

## 7. Main risks

| Risk | Mitigation |
|---|---|
| A phone backgrounds and the round breaks | Shared Mode, plus prototype tests 3 and 4 before building more |
| First-person touch controls feel bad | Test controls first: toggles, aiming help, sensitivity |
| **Voice chat abuse and moderation** | Version 1 is friends-only rooms by code, with no voice with strangers. Mute, block, report, a contact address and a privacy policy before launch. Apple's guideline 1.2 asks for these and rejects "random or anonymous chat". Vivox moderates text only (Safe Text); I found no voice moderation product. |
| **Store age rating** | Answer Apple's and Google's (IARC) forms honestly: horror, player-vs-player violence and voice chat all count. Keep it spooky, not gory 💡. I expect a teen rating, but the forms decide. |
| Looks like a copy of R.E.P.O. | Our own name, art, monsters, sounds and store text |
| Photon free plan is full | Upgrade before soft launch; show a "servers busy" message |
| Voice fails or the mic is refused | The game stays playable without voice |

## 8. Costs (checked 23 Dec 2026)

| Item | Price | Link |
|---|---|---|
| Unity | **Personal is free** if *your business* had under $200K of revenue plus funding in the last 12 months. Otherwise you need Pro at $2,310/yr. The Runtime Fee was cancelled in 2024. | https://unity.com/pricing |
| Photon Fusion | **Free: 100 at once, launch allowed** (one app per account, hard cap of about 25 full rooms). **Basic: 200 at once, $8/month.** Live: 500 at once, $125/month. "100 Plus": 100 at once, $95 one-time for 12 months. | https://www.photonengine.com/fusion/pricing |
| Vivox | Free up to 5,000 talking at once | https://unity.com/products/gaming-services/pricing |
| Apple Developer | $99/year | https://developer.apple.com/programs/ |
| Google Play | $25 once | https://support.google.com/googleplay/android-developer/answer/6112435 |

"At once" means people online at the same moment, not downloads. **The starting cost is about $99 a year plus $25 once, if Unity Personal applies to you.** Phones, art and sound are not priced.

## 9. Decisions (approved 23 Dec 2026)

These were open questions in v0.1. All five were approved as recommended.

1. **Friends only.** Friends join with a room code only; no strangers in version 1. ✅
2. **If everyone dies,** delivered items still count, but the round is marked **Failed**. ✅
3. **Players hurt each other** by shoving and throwing items. No guns. ✅
4. **Players can't fight ghosts,** only hide, run or distract them. ✅
5. **Dead players hear each other;** living players can't hear them. ✅

Also decided: Unity, first person, co-op with a shared team score, at most 4 players, Photon multiplayer and Vivox voice (both added after the offline prototype). "Night Haul" is only a working title.

**Not yet confirmed:**
- Ghost hand-over and items surviving their carrier leaving come from summarised Photon docs and need testing.
- The 10-second timeout is from Photon's general docs, not Fusion's.
- I didn't open Vivox's iOS page.
- I didn't see Apple's exact age-rating questions.
- The R.E.P.O. wiki wouldn't open (HTTP 402).
- The name "Night Haul" hasn't been checked for existing use.
