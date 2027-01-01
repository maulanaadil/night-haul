# The itch.io page

Text and settings for the page, ready to copy. The cover is `docs/images/cover.png`; the other pictures in `docs/images` are the screenshots.

## Settings

| Field | Value |
|---|---|
| Title | Night Haul |
| Short description | Rob an abandoned house at night. Don't let the kuntilanak touch you. |
| Kind of project | HTML |
| Release status | Prototype |
| Pricing | No payments |
| Upload | The zip made below. Tick "This file will be played in the browser". |
| Embed options | Click to launch in fullscreen |
| Frame options | Mobile friendly. If there is a choice of orientation, pick landscape. |
| Generative AI | Answer itch.io's question for whatever was used, code included. |
| Genre | Survival |
| Tags | horror, first-person, ghosts, stealth, survival-horror, singleplayer, 3d, unity, indonesia |

## The zip

Build for the web first (see the [README](../README.md#build-for-the-web)), then run this from the project folder:

```sh
mkdir -p Builds/Release && rm -f Builds/Release/NightHaul-web.zip
(cd Builds/Web && zip -q -r -X ../Release/NightHaul-web.zip . -x '*.DS_Store')
```

Save the page as a draft and play it there on a phone and a computer before making it public.

## Description

**The house has been empty for years. Almost.**

Break in, grab what is worth money and carry it out to your van. You have six minutes, a flashlight and no way to fight back.

Three kuntilanak, ghosts from Indonesian folklore, haunt the house. Each one hunts in her own way.

- **Haul $1,200 of loot.** It only counts once it is in the van, and heavy things slow you down.
- **Listen.** You can hear them weep and laugh through the house. They can hear you too: running is loud, crouching is silent.
- **Hide.** Slip into a closet or under a bed, and wait for her to leave.
- **Run.** When she gasps, she has noticed you. Once she is chasing you, one touch is the end.
- **Get out.** The front door slams shut when a ghost comes in.

Sixteen rooms on three floors. Play with headphones, in the dark.

### Controls

**Phone:** turn it sideways. Your left thumb walks and your right thumb looks around. Push the stick to its edge to run.

**Computer:**

| Key | Action |
|---|---|
| WASD and mouse | Walk and look |
| Shift | Run |
| C | Crouch |
| E | Grab, drop, hide |
| Q | Shove or throw |
| F | Flashlight |
| L | Leave in the van |
| Esc | Free the mouse |

Too dark? Change the brightness in Settings.

### Before you play

- **Warning:** flickering lights, sudden loud sounds, blood and frightening figures.
- This is an early prototype for one player. Playing with friends is planned, but not built yet.
- The download is about 85 MB, so use Wi-Fi if you can.
- Something broken, too hard or too easy? Please leave a comment and say which phone or computer you use.

### Credits

Made with Unity. Models and textures from Poly Haven, character parts from Microsoft Rocketbox, sounds from FSD50K and Freesound, fonts by Dot Colon, globe map from NASA.
