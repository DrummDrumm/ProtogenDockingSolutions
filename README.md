# Protogen Systems Docking Solutions

A Space Engineers client plugin (Pulsar) that helps you dock: a full-screen **dock camera** on your connector's face
with docking guidance, the **DOCK - Docking Assist** LCD script for any screen, and an **API** that other plugins
and mods use to show the docking pictures and the dock camera feed on their own screens.

It works alone, and with other plugins through its API (see [Working with other plugins](#working-with-other-plugins)).

It also has a **picture-in-picture** dock camera window you can move and resize, and **quality presets** that trade
picture for frame rate.

Client-side only: nothing extra is sent to the server, and other players see nothing.

**Bugs, questions and feature requests:** join the [Protogen Systems Discord](https://discord.gg/7385kKGj8T), or open an
[issue on GitHub](https://github.com/DrummDrumm/ProtogenDockingSolutions/issues). For a bug, say what you were doing and what happened, and
add a screenshot or your game log if you can (check the log for personal details before posting it).

It switches itself off while you're in admin mode or AFK, as some servers' plugin rules require (SDX2's, for one).
Admin mode means creative tools, any admin-menu toggle, the admin menu being open, or the spectator camera. AFK means
no key, mouse or controller input for 30 s, and applies in multiplayer only. While it's off:
- the dock camera stops, and you turn it back on yourself;
- the picture-in-picture window is hidden;
- Docking Assist screens show only "Docking Assist paused", with no live picture;
- `/dock` commands, toolbar actions and API calls do nothing.

The settings window still opens.

## Install

Pulsar → Plugins → **Protogen Systems Docking Solutions** → enable, restart the game. For a local build, run
`Deploy-LocalDev.ps1` (with the game closed), then enable it under Pulsar's local plugins.

## Dock camera (full screen)

![The dock camera with guidance, tactical style](docs/images/preview-tactical-full.png)

`/dock` (or the cockpit toolbar's **Dock Camera: on / off**) moves the cockpit's first-person view onto your
connector's face, looking straight out along its axis, with a video-feed look (scanlines, vignette, REC, timestamp)
and docking guidance on top. You stay in the seat, so you keep flying.

- **On screen:** the crosshair is your connector's axis. Brackets mark the dock (an arrow at the screen edge when it's
  out of view), and rings mark its approach corridor. The strip along the bottom gives range, closing speed against
  a safe speed for that range, offset, drift and alignment. The line above it says what to do next: TURN LEFT 12°,
  SLIDE RIGHT 1.2 M, SLOW DOWN, READY - LOCK, LOCKED.
- **Turn cue:** a diamond by the crosshair shows which way to turn to face the dock square, with the turn beside it
  (for example RIGHT 12°, UP 3.5°: yaw and pitch, as the dock camera sees them). Turn towards the diamond and it slides
  into the crosshair; it rides the rim with an arrow when you're 45° or more off, and goes away once you're square.
  Every Docking Assist style shows it too.
- **Lock range** uses the game's own test: connection points within 0.59 m and faces within 45° of square.
- **Third person** (V, or the controller's camera button) pauses it and brings back the normal chase view. Go back to
  first person and the dock camera returns.
- **Leave it like a camera block's view:** F (Use), or X on a controller, turns the full-screen dock camera off and keeps you in the seat; press it again to leave the seat as usual. Picking a camera block on the hotbar (or any other view taking over) also turns it off, so that camera's picture shows.
- It switches off by itself 2.5 s after the connector locks, or when you leave the seat (or the remote control).
- How it works: a postfix on the cockpit's `ControlCamera` (with a Remote Control, on the view's owner: your character or the cockpit you sit in) sets the camera from the connector. Nothing extra is rendered.

**Docking Assist view:** `/dock mode assist` (or the toolbar's **Dock Camera: camera view / Docking Assist**) makes the
full-screen dock camera show the Docking Assist across the screen, with the live camera picture in its view box and the
scope, gauges and next step beside it. `/dock mode cam` goes back to the camera view with its guidance. The assist view
renders the picture the way the PiP does, so it follows the PiP's quality preset (at least 720 px tall).

## Remote-controlled ships

Everything here also works while you fly a ship through a **Remote Control** block, for drones, unmanned miners and
other remotely operated craft: the dock camera, the PiP, the guidance, steering from the camera, the docking dampener
and the Docking Assist screens all use the remotely controlled ship and its connectors, as if you sat in its cockpit.

- The game's remote view has no first person of its own, so **V** pauses and resumes the full-screen dock camera
  (the toolbar's view switch does the same). **F** turns the dock camera off and keeps you on the remote; press it
  again to let go of the remote as usual.
- Picking a camera block on the hotbar turns the dock camera off, as in a cockpit.
- On SDX2 the remote ship still follows the server's drone rules, and it is concealed (and stops) beyond 25 km of any
  player.

## Picture-in-picture dock camera

![The picture-in-picture window, tactical style](docs/images/preview-tactical-pip.png)

A small live window of the dock camera (your connector's face, looking out) while you fly from the normal view, with
the dock camera's guidance on top: crosshair, brackets on the dock, corridor rings and the readout strip. Turn it on
with the cockpit toolbar's **Dock Camera: picture-in-picture on / off** or `/dock pip`. It only shows while a free
connector of yours is within range of a dock (the *Up by itself near a dock* range if that's on, else *Look for docks
within*), and goes once you're connected or out of range; it comes back by itself when you're in range again.

- **Adjustable:** `/dock pip mouse` (or `/dock pip edit`, or the toolbar's **Dock PiP: move / resize with the mouse**) opens an editor over
  the live window. Drag it anywhere (it anchors to the nearest screen corner), drag the corner square or use the mouse
  wheel to size it, Shift + wheel to change its shape, right click for the next corner, R to reset. Enter saves, Esc
  cancels. The other Protogen Systems plugins' HUD panels (blue) and the game's HUD (grey) show as labelled outlines while you place it. The toolbar also has **Dock PiP: next corner**, and `/dock pip size`, `corner`,
  `pos`, `aspect` and `overlay` set it exactly.
- **Two modes:** `/dock pip mode cam | assist` (or the toolbar's **Dock PiP: dock camera / Docking Assist**). `cam`
  is the dock camera picture with its guidance; `assist` is the Docking Assist screen (scope, range and closing-speed
  gauges, next step) with the live picture in its view box.
- **Comes up by itself in third person:** while the full-screen dock camera is on and you press V for third person,
  the PiP appears (even if it's switched off); back to first person and it goes, as the full-screen view returns.
  `/dock pip auto off` stops that.
- **Pops up near a dock (optional):** set **Up by itself near a dock** in the settings window (Ctrl+Alt+D) to a range,
  or `/dock pip near 50`. While you sit in a cockpit and your connector comes within that many metres of the dock it
  would go to, the PiP appears; it goes again a little further out (so it doesn't flicker at the edge) and once you're
  connected. Off by default. Docks are only looked for within *Look for docks within* (300 m by default). It runs on
  your PC only: it reads positions your game already has and sends nothing.
- It hides while the full-screen dock camera is up (same view) and when the game HUD is hidden.
- **How it works:** after the game's own scene render, the plugin renders the scene a second time from the dock camera
  into a small texture and puts it in the window (the technique Target View uses). That's one extra scene render per
  PiP picture, so its rate and sharpness come from the quality preset. Flares, shadow-map and reflection-probe updates,
  offscreen LCD rendering and LOD changes are always skipped for it.

## Flying while docking

Both are off by default and run on your PC only: they change the move and rotate input your seat already sends,
so nothing extra goes to the server.

- **Steer from the camera:** while the dock camera's picture is up, your controls are relative to where it looks.
  W flies the way the camera faces, A/D and Space/C move left, right, up and down in its picture, and the mouse and Q/E
  turn the ship about the camera's own axes. Full screen and PiP have separate toggles: **Steer from the full-screen
  camera** (`/dock steer on`) and **Steer from the PiP** (`/dock pip steer on`). Both are also toolbar actions.
  It only applies while you're docking: once you're connected, the view is off, or the connectors are out of range
  again, you're back on the seat's normal controls, and the toggles switch themselves off (switch it on again next dock).
  The dampener works the same way, but keeps its setting.
- **Views off after docking:** once the connector you were docking with connects, the dock camera (or full-screen
  Docking Assist) and the PiP hide after a time (settings window, 0-60 s, default 3), or never (*Never (keep up)*:
  they stay up on the docked pair). They don't move on to another free connector. Once that connector lets go, the
  PiP comes back in range as before (switched on, or the near-a-dock pop-up). Camera feeds on LCDs aren't affected and keep showing.
- **Steer from the camera: Auto** (settings window *Steer from the camera* → *Auto while docking*, or `/dock steer auto`):
  steering from the camera comes on by itself as soon as a dock is in range with the dock camera or PiP up, with a
  warning on screen, and goes off when docking ends. **Your controls change without you pressing anything**, so only
  use it if you expect that. The steer key or toolbar action switches it off (and back on) for that dock;
  `/dock steer manual` goes back to switching it on by hand. *Auto, full screen only* (`/dock steer autofull`) does the
  same in the full-screen dock camera only; the PiP never steers.
  To flip it mid-dock, bind **Steer on / off key** in the settings window (click it, then press the key with any
  Ctrl / Alt / Shift; Backspace clears it), or put **Dock Camera: steer from the camera on / off (the view that's up)**
  on the toolbar. Both switch steering for the view that's up: full screen, else the PiP; with neither up, both
  together. The key isn't taken from the game, so pick one that does nothing else in a cockpit.
- **Docking dampener:** while you're docking (the dock camera or PiP is up, a dock is picked, and you're not yet
  connected), a key you hold sets a speed instead of full thrust: the ship flies that way at up to the **speed limit**
  (0.5-200 m/s), and speeds up or slows down no harder than the **acceleration limit** (0.1-50 m/s²). Speed is
  measured against the dock's ship or station, so a moving carrier counts as standing still, and a held up or down key
  allows for gravity. Only the keys you press are limited: the other axes, and everything once you let go, are left to
  the game's own dampeners (with them off, the ship drifts). If you're already going faster than the limit along a key
  you press, it slows to the limit with all the thrust there is. Set both in the settings window, or use
  `/dock damp speed 3` and `/dock damp accel 1.5` (`/dock damp off` turns it off).
- **Dampener auto:** the dampener's limits come down as the dock gets closer, to the safe closing speed the Docking
  Assist advises for that range (10 m/s at 100 m and beyond, about 2 m/s at 20 m, 0.5 m/s in the last few metres),
  and the acceleration limit with them (0.3 × that speed per second). Holding a key can then never take you into the
  assist's red SLOW DOWN (1.6 × the safe speed). It never goes above your own two limits. Setting **Dampener auto**,
  `/dock damp auto`, or the toolbar action.
- **Dampener pause after undocking:** when one of your connectors lets go, the dampener stays off for a time
  (0-120 s, default no pause) or *Until out of range*, so it only works on the way in and you can leave at full thrust.
  A message says so when you undock.
- **The dampener's range** is the PiP's pop-up range (*Up by itself near a dock*, 50 m by default): it works while a
  free connector of yours is that close to a dock, whether or not the dock camera or PiP is up.

## Docking Control (radio calls)

![The Docking Control panel](docs/images/preview-control-panel.png)

Off by default. `/dock atc on`, the toolbar's **Docking Control: on / off**, or **Radio calls** in the settings window
(Ctrl+Alt+D) adds air-traffic-control style radio
calls to your own docking: you ask for docking, *Control* approves it and assigns you a berth, and as you come in it
says "reduce speed", "go around", "cleared to dock", "docked" and, when you ask, "departure cleared".

It's flavour only. There's no real controller, queue or other traffic: every call follows your own ship and the dock
Docking Solutions picked for it. "Cleared to dock" means your approach looks right, not that the way is clear. It runs on
your PC only, sends nothing, and other players hear nothing.

- **Call Control** with the toolbar's **Docking Control: request docking** (departure while docked), `/dock atc request`,
  or a key you set (`/dock atc key Ctrl+Alt+R`). While docked, the same call asks for departure.
- **By itself:** `/dock atc auto on` asks for docking as soon as a dock comes within Control's range (2000 m by default,
  `/dock atc range <300-5000>`), once per way in and never on the way out.
- **Who answers:** the dock's station or ship, by its grid name ("Tycho Station Control"); an unnamed grid is *Station
  Control* or *Ship Control*. The connector is named as it's named in the game, without tags like `[Dock]`.
- **The calls:**
  - approval with the berth and the speed (10 m/s inside 100 m, the assist's safe speed);
  - "reduce speed" when you're in the assist's red (at most once until you've been at a fine speed for 5 s);
  - "cleared to dock" within 40 m;
  - "go around" when you pass the dock's face (at most every 20 s);
  - a new berth when Docking Solutions settles on another connector;
  - "docked", "departure cleared" and "safe flight";
  - "approach cancelled" when the dock is out of sight for 8 s or you fly well out of range.
- **Berths:** Control gives each connector an official-sounding name of its own (*Berth C-12*, *Dock 27*, *Bay Delta-4*;
  *Docking Port 2* on a ship), whatever the block is called. A connector keeps its name, and a station uses one style.
  Docking Solutions guides you to the right one, so there's nothing to look up.
- **Conversation:** each call is put together from parts, so it comes out many ways and wordings aren't reused until
  others have had a turn. The talk follows how it's going: you give your distance and read Control's calls back, a second
  speed warning is sharper than the first, a clean or a messy docking gets a remark, and a station you've docked at
  since the world was loaded may welcome you back.
- **Voice:** **Voice** in the settings window or `/dock atc voice auto | standard | belter` picks who talks. *Auto* (the
  default) answers in Belter creole mixed with English at a Belt station (a name with Ceres, Tycho, Eros, Pallas, Vesta,
  Hygiea, Medina, Anderson, Belt, OPA...) and in standard radio talk elsewhere. Stations named for Mars (or MCRN) sound
  more military and those named for Earth, Luna or the UN more official.
  *"Ko, Rocinante. Dock 27, im gutegow. 10 m/s inside 100 m, sasa ke?"*
- **Panel background:** in the settings window, from *Solid* down to *None*, where only the text and the edge mark stay
  over the game. On Virtual Displays the Comms console's DOCK channel follows that plugin's own background setting.
- **Out of the way:** the panel, the PiP and the dock camera's overlay hide while a full-screen star map (the Star Map mod's or the 3D Star Map plugin's), the pause menu or another window is open, and come back when it closes. Chat doesn't hide them. While another plugin's window that's up (Target View, a map's destination view) sits where the PiP is set, the PiP moves to the nearest free spot (beside that window, or a free corner) and goes back when that window closes.
- **Where they show:** in their own HUD panel (move and size it in the settings window's Look tab); in the
  full-screen dock camera and the full-screen Docking Assist, in the header in place of the title and the connector
  names, so they cover neither the view nor the alignment readouts; in the chat with **Panel + chat**; and, with the
  Virtual Displays plugin, on its Comms console's *DOCK* channel (other plugins and mods can read them through the API's
  `ControlCalls`).

![A call in the full-screen Docking Assist's header](docs/images/preview-holo-full-radio.png)
- **The panel** shows the last six lines in the theme's colours: yours dim, Control's in the text colour, green for
  clearances and amber for warnings. It fades out 15 s after the last line. It's a HUD panel of its own, apart from the
  PiP: move and size it in the settings window's Look tab (drag it in the screen preview, or its corner square), in the
  PiP editor, or from Virtual Displays' HUD tab (it's reported to the other Protogen Systems plugins as *Docking
  Control*). It grows down to its box's height; when it's full, the oldest lines go first. `/dock atc chat on` also puts
  the lines in your chat, shown to you only.

## Settings per ship

The settings window's **Settings for** box (bottom left) picks what you are changing:
- **All ships (global)** changes the global settings.
- **This ship** gives the ship you're sitting in its own settings, starting from a copy of the global ones. They are
  used whenever you sit in a ship with that name, so ships with the same name share them. The dock camera's spot per
  connector stays shared.

Switching a ship back to global keeps its own settings for later: pick **This ship** again and they come back. The
chat commands are `/dock ship save` (this ship gets its own settings), `/dock ship global` (back to global) and
`/dock ship` (which settings are in use). The files are in `Storage\ProtogenDockingSolutions\Ships\<ship name>.ini`;
a ship that is back on global has its file renamed to `.ini.off`.

## Quality and performance presets

`/dock quality performance | balanced | quality | ultra` (or the toolbar's **Docking: next quality preset**):

| Preset | PiP pictures / s | PiP sharpness (max height) | PiP SSAO + bloom | Docking Assist screens | LCD camera (pictures / s, max height) | Looking for docks |
|---|---|---|---|---|---|---|
| `performance` | 15 | 270 px | off | 3 / s | 3 / s, 180 px | every 3 s |
| `balanced` (default) | 30 | 450 px | off | 6 / s | 10 / s, 270 px | every 1.5 s |
| `quality` | 45 | 720 px | on | 6 / s | 20 / s, 360 px | every 1.5 s |
| `ultra` | 60 | 1080 px | on | 6 / s | 30 / s, 512 px | every 1 s |

`/dock pip fps <5-60>`, `/dock pip res <180-1080>` and `/dock pip effects on|off` set one value and switch to `custom`.
The full-screen dock camera costs nothing extra at any preset: it moves your own view rather than rendering another.

## Docking Assist on screens

<img src="docs/images/preview-dockassist-lcd.png" alt="Docking Assist on an LCD" width="420">

Pick **DOCK - Docking Assist** in any screen's Script list: LCDs, and cockpit, seat and modded screens (the SDX2
crash couches included). The script id keeps its old `ScriptHud:dock.view` name, so screens already set to it keep working.

The view box shows the **live dock camera picture** (from your connector's face, looking out), with the assist drawn
over it:
- the dock's ship as an outline box
- the dock's face
- an approach tunnel of square gates at 2–150 m, with your connector's square for rolling square to it
- an offset scope
- range and closing-speed gauges
- a phase badge (APPROACH, TURN, LINE UP, FINAL, LOCK READY, LOCKED, TOO FAST, OVERSHOT, NO DOCK)
- the next step

Wide screens put the gauges beside the view; square and tall ones put them below it.

**The live picture** is rendered by your own game, like the PiP, into a small texture the screen shows under the
assist. Only screens within 150 m of you and in view get one, and one picture is rendered per frame, so several screens
share the rate. It needs the PiP's renderer hooks; if they fail after a game update, screens fall back to the drawn view.
`/dock lcdcam off` turns it off (the drawn view only, no rendering cost). The quality preset sets its rate and
sharpness (table above); above 6 pictures a second the plugin redraws the screen between the game's own updates.

## Which connectors: works with any connector block

Docking uses every block the game treats as a connector (`MyShipConnector`): vanilla, SDX2's
`sdx_connectorDocking*`, and any modded connector. Connectors in ejector mode are skipped. There are no subtype lists
to keep up to date.

- **Yours:** a connector with the **dock tag** (`[Dock]`) in its name is picked first. Otherwise it's one that's
  connected or can connect, then the free one nearest a dock. Mechanical subgrids (rotors, pistons, hinges) count as
  the ship.
- **The dock:** the connector yours can connect to. Otherwise it's the nearest working, free, same-size connector
  within range (300 m) that isn't an enemy's, preferring ones facing you.
- **Leave one out:** put the **ignore tag** (`[NoDock]`) in a connector's name and it's never used, as yours or as a dock.
- `/dock tag <text>`, `/dock ignore <text>` and `/dock range <m>` change these.

Pick by hand with **Dock: next connector of yours** and **Dock: next dock to aim at**, from the toolbar or with
`/dock next` and `/dock target`. That choice is shared by the dock camera and the screens, and it never switches your view.

## Commands

| Command | What it does |
|---|---|
| `/dock` | what the dock camera is doing |
| `/dock on` / `off` | the full-screen dock camera |
| `/dock next` / `target` | your next connector / the next dock |
| `/dock view` | first / third person (as V) |
| `/dock offset <forward> [<up> <right>]` | moves the dock camera's spot for the connector in use (metres), saved per connector; `/dock reset` puts it back on the face |
| `/dock mode cam \| assist \| next` | the full-screen dock camera shows the camera view, or the Docking Assist with the live picture |
| `/dock style holo \| tactical \| bracket \| glass \| radial \| classic \| sleek \| next` | the Docking Assist's look: **Holo Line** (default; cyan, thin lines, slim side rail), **Tactical Phosphor** (green, boxed readouts and segmented bar gauges on a left rail), **Vector Bracket** (amber, cut-corner panels along the bottom, octagon scope), **Glass** (the picture fills every screen, readouts on dark see-through cards, mint accents), **Radial HUD** (a ring reticle over the full-screen picture: range fills the left arc, closing speed the right one, roll marker on top, offset dot inside) **Classic** (the original layout) or **Sleek** (Classic's layout with a lighter hand: thin lines, proportional lettering, glass panels, pill badge, slim gauges with dot markers, ice white and teal). Each has a full-screen layout (big live picture) and a PiP/LCD layout (picture full-bleed, readouts over it). Toolbar: **Docking Assist: next style** |
| `/dock style full \| pip \| lcd <style> \| next \| same` | a look for one place only: the full-screen dock camera, the PiP or the LCDs; `same` makes it follow the main style again. `/dock style` on its own lists the main style and any place that has its own. A single LCD can have its own look too: put a line `DockStyle=radial` (any style name) in its **Custom Data**; that beats the LCD setting |
| `/dock pip` | the picture-in-picture dock camera on / off; `/dock pip help` lists its settings |
| `/dock pip mouse` (or `edit`, `window`) | move and resize the PiP window with the mouse |
| `/dock pip mode cam \| assist \| next` | the PiP shows the dock camera, or the Docking Assist with the live picture |
| `/dock pip auto on \| off` | the PiP comes up by itself while the full-screen dock camera is in third person |
| `/dock pip near on \| off \| <metres>` | the PiP pops up by itself when your connector comes within that range of a dock |
| `/dock pip size <10-80>`, `bigger`, `smaller`, `corner tl\|tr\|bl\|br\|next`, `pos <x%> <y%>`, `aspect 16:9\|4:3\|1:1\|<w/h>`, `overlay on\|off`, `reset` | the PiP window: height (% of the screen), corner, margins from it, shape, guidance on top |
| `/dock steer on \| off` | move and rotate relative to the full-screen dock camera while it's up |
| `/dock pip steer on \| off` | move and rotate relative to the PiP's camera while it's up |
| `/dock damp on \| off \| speed <m/s> \| accel <m/s2>` | the docking dampener and its limits |
| `/dock ship [save \| global]` | this ship's own settings, or the global ones |
| `/dock lcdcam on \| off` | the live dock camera picture on Docking Assist LCDs |
| `/dock atc on \| off \| request \| auto on\|off \| range <m> \| chat on\|off \| key <keys> \| voice auto\|standard\|belter \| clear` | Docking Control radio calls (see above); `/dock atc help` lists them |
| `/dock quality performance \| balanced \| quality \| ultra \| next` | the quality preset (above) |
| `/dock pip fps`, `res`, `effects` | one quality value by hand (`custom`) |
| `/dock theme amber \| cyan \| green \| white \| auto \| file` | colours; `auto` follows a theme another plugin hands over |
| `/dock tag`, `/dock ignore`, `/dock range` | see above |

Toolbar actions on every cockpit and control block keep their old ids, so existing toolbar slots
keep working:
- **Dock Camera: on / off**
- **Dock: next connector**
- **Dock: next dock**

New with the PiP:
- **Dock Camera: picture-in-picture on / off** (shows PiP / Off)
- **Dock PiP: next corner** (shows TL, TR, BR, BL)
- **Dock PiP: move / resize with the mouse**
- **Dock PiP: dock camera / Docking Assist** (shows Cam or Asst)
- **Dock Camera: camera view / Docking Assist (full screen)** (shows Cam or Asst)
- **Docking: next quality preset** (shows Perf, Bal, Qual, Ultra or Cust)

New with Docking Control:
- **Docking Control: on / off** (shows ATC or Off)
- **Docking Control: request docking (departure while docked)** (shows Call)

## Settings

**Settings window:** Pulsar's **Config** button for the plugin, or **Ctrl+Alt+D** in game, opens a window with the
dock camera's and the PiP's view, the PiP's corner, size and shape, the quality preset, the LCD camera, the dock and
ignore tags, the search range, and Docking Control (radio calls, asking by itself, the call key). Changes apply at once and are saved when the window closes; **Defaults** puts them
all back (the dock camera's spot per connector is kept). The **Look** tab has the Docking Assist's styles (everywhere,
and for full screen, the PiP and LCDs) and the colours, next to previews drawn from a made-up approach (*Turning to
face*, *Lining up* or *Final metres*); they change as you pick. The big preview is your whole screen: the PiP is drawn
in its style at its real place and size, as it looks when it's up. Drag it to move it and drag its corner square to
size it; the change is kept like any other setting. Around it, the HUD panels of the other Protogen Systems plugins you
run (Virtual Displays, Suit HUD and so on) show in blue and the game's own HUD (toolbar, status, chat and so on) in grey,
so you can keep them apart. Panels that only show for a while, like another plugin's camera window, are dashed; faint
ones are hidden right now. Below it are the full-screen view and an LCD. Virtual Displays' HUD tab can move and resize
the PiP too. The PiP editor shows the same outlines. The **Help** tab has brief instructions
and explanations for every feature. Everything is also in the file:

`%AppData%\SpaceEngineers\Storage\ProtogenDockingSolutions\DockingSolutions.ini`. Saving the file reloads it in game.
A ship with its own settings uses `Ships\<ship name>.ini` in that folder instead (see *Settings per ship*). Both files have the same keys.

| Key | Default | |
|---|---|---|
| `DockCamOffsets` | | `connectorId:forward:up:right`, space-separated |
| `DockTag` | `[Dock]` | picked first as yours |
| `IgnoreTag` | `[NoDock]` | never used |
| `TargetRange` | `300` | how far to look for docks, 20–5000 m |
| `ThemeSource` | `auto` | `auto` = another plugin's theme when one is handed over; `file` = the colours below |
| `ThemeMain`, `ThemeDim`, `ThemeGood`, `ThemeWarn`, `ThemeBad`, `ThemeText`, `ThemeBackground` | amber | `r,g,b[,a]` or `#rrggbb` |
| `ThemeFont`, `ThemeNumberFont` | `White`, `Monospace` | |
| `Quality` | `balanced` | `performance`, `balanced`, `quality`, `ultra` (sets the five values below on load) or `custom` (uses them as written) |
| `PipFps`, `PipRes`, `PipEffects` | `30`, `450`, `off` | PiP pictures a second (5-60), max picture height (180-1080), SSAO + bloom |
| `LcdEvery` | `1` | Docking Assist screens redraw every n-th run (runs are 6 a second) |
| `LcdFeed` | `on` | the live dock camera picture in Docking Assist screens' view box |
| `LcdFps`, `LcdRes` | `10`, `270` | its pictures a second (1-30) and max height (120-1024) |
| `ScanEvery` | `1.5` | seconds between looking for docks |
| `PipOn` | `off` | the PiP |
| `PipCorner`, `PipX`, `PipY` | `tr`, `1.5`, `12` | corner, and margins from it in % of the screen's width / height |
| `PipSize`, `PipAspect` | `28`, `1.778` | height in % of the screen's height (10-80), width / height (0.5-3) |
| `PipOverlay` | `on` | the dock camera's guidance over the PiP |
| `PipMode` | `cam` | `cam` = dock camera with guidance; `assist` = the Docking Assist with the live picture in its view box |
| `PipAuto` | `on` | the PiP comes up by itself while the full-screen dock camera is in third person |
| `PipNear` | `off` | the PiP pops up by itself while your connector is within `PipNearRange` of a dock |
| `DockedOff` | `3` | seconds after docking before the dock camera and PiP switch off (0-60), or `never` to keep them up; LCD feeds stay |
| `PipNearRange` | `50` | that range in metres (5-300), from any free connector of yours |
| `SteerFull` | `off` | move and rotate relative to the full-screen dock camera while it's up |
| `SteerPip` | `off` | move and rotate relative to the PiP's camera while it's up |
| `SteerAuto` | `off` | steering from the camera comes on by itself as soon as a dock is in range (with a warning) and goes off when docking ends |
| `SteerAutoPip` | `on` | with `SteerAuto`, the PiP steers by itself too (`off` = only the full-screen dock camera) |
| `SteerKey` | *(none)* | a key that switches steering for the view that's up, e.g. `Ctrl+Alt+K` (key names as in the game's MyKeys: `K`, `F6`, `NumPad5`...) |
| `Damp` | `off` | docking dampener: while docking, the keys you press ask for a speed and acceleration is limited; letting go is left to the game |
| `DampSpeed` | `5` | its speed limit in m/s (0.5-200), relative to the dock's ship or station |
| `DampAccel` | `2` | its acceleration limit in m/s² (0.1-50) |
| `DampUndock` | `0` | seconds the dampener stays off after a connector lets go (0-120), or `range` = until out of range |
| `DampAuto` | `off` | the limits come down near the dock, to the assist's safe speed for the range |
| `CamMode` | `cam` | the full-screen dock camera: `cam` = camera view with guidance; `assist` = the Docking Assist with the live picture |
| `AssistStyle` | `holo` | the Docking Assist's look: `holo`, `tactical`, `bracket`, `glass`, `radial` or `classic` |
| `FullStyle`, `PipStyle`, `LcdStyle` | (empty) | a look for the full-screen dock camera / the PiP / the LCDs only; empty = `AssistStyle`. An LCD's Custom Data line `DockStyle=<style>` beats `LcdStyle` for that LCD |
| `Atc` | `off` | Docking Control: radio calls for your own docking (flavour only) |
| `AtcAuto` | `off` | Control asks for docking by itself when a dock comes within `AtcRange` |
| `AtcRange` | `2000` | how far Control answers, 300-5000 m |
| `AtcChat` | `off` | Control's lines also go into your chat (shown to you only) |
| `AtcKey` | *(none)* | a key that calls Control, e.g. `Ctrl+Alt+R` |
| `AtcVoice` | `auto` | who talks: `auto` (Belter creole at a Belt station, standard elsewhere), `standard`, `belter` |
| `AtcX`, `AtcY`, `AtcWidth`, `AtcHeight` | `1.5`, `43`, `30`, `22` | the Control panel's box: left edge, top, width and height, in % of the screen; while the PiP window is up, the panel slides clear of it (below, else above, else beside it) |
| `AtcSeconds` | `15` | how long the panel stays after the last line (3-120 s) |
| `AtcBackground` | `100` | how solid the Control panel's background is: 0 (none, text only) to 100 (solid) |

## API for other plugins and mods

Copy [`Api/DockingSolutionsApi.cs`](Api/DockingSolutionsApi.cs) into your mod or plugin. It uses only types on the mod
whitelist, so a client-side mod script can use it as well as a plugin. It talks over the game's mod messages (channel
`0x50524F544F444F43`) and never reaches the server.

```csharp
var dock = new ProtogenDocking.Api.DockingSolutionsApi();
dock.Load(() => MyLog.Default.WriteLine("Docking Solutions ready"));   // LoadData / BeforeStart
...
// the figures, for your own HUD
var r = dock.Reading(seat);               // Range, Closing, OffRight, OffUp, Misalign, Yaw, Pitch, Advice, Locked, ...
// the Docking Assist as LCD sprites, into any LCD frame (or your own sprite drawer)
var sprites = new List<MySprite>();
dock.DrawAssist(seat, new Vector4(0, 0, 512, 512), false, myScreenState ?? (myScreenState = dock.NewScreen()), sprites, surface);
frame.AddRange(sprites);
// a live dock camera feed: render a camera at this spot, with this field of view, then lay the overlay on it
var f = dock.CameraFrame(seat);           // Item1 ok, Item2 world matrix, Item3 the connector's grid
float fov = dock.LensFovY(w, h);
dock.DrawOverlay(seat, new Vector4(x, y, w, h), myOverlayState, sprites);
...
dock.Unload();                            // UnloadData
```

| Call | |
|---|---|
| `IsReady`, `Version` | the plugin answered |
| `Active()`, `Showing()` | the full-screen dock camera is on / is filling the screen (HUD plugins can step aside) |
| `Command("on")` | runs a `/dock` command and returns its message |
| `Pair(grid)` | the connector in use and the dock it's lined up with |
| `Reading(block)` | the docking figures, as a dictionary |
| `CameraFrame(block)` | the dock camera's world matrix for a screen or seat on that ship |
| `LensFovY(w, h)` | the field of view to render a feed with, so the overlays line up |
| `AssistViewBox(w, h)` | where the Docking Assist's view box is on a w × h screen, for putting a live feed in it |
| `NewScreen()` | the per-screen drawing state to pass back each draw |
| `DrawAssist(...)`, `DrawOverlay(...)` | the pictures as LCD sprites; pass the surface to measure text exactly, or none for HUD pixels |
| `SetOpacity(state, opacity)` | how solid that screen state's backing is: 1 solid (default), 0 none (lines, text and bright marks only); between, the backing at that opacity and dark boxes at 0.25 + 0.75 x opacity |
| `SetTheme(dict)` | hand over your colours (`Main`… as `Color`, `Vector4` or `"r,g,b"`, plus `Font`, `NumberFont`); `null` = back to the player's |
| `GetOffset(connector)`, `SetOffset(connector, v)` | the dock camera's spot per connector (X forward, Y up, Z right) |
| `ControlOn()`, `ControlCalls(since)` | Docking Control is on; its radio calls numbered after `since` (the last 40): number, speaker, text, level (0 normal, 1 good, 2 warning), said by you, UTC time. Virtual Displays' Comms console shows them |

Load order doesn't matter: the client asks on `Load` and the plugin answers then, and it also announces itself when
the world loads. New entries may be added; `Version` changes only for breaking changes.

## Working with other plugins

**Protogen Systems - Virtual Displays** uses this API for its *DOCK - Docking Assist* and *CAM - Dock camera* screens,
and steps its screens aside while the full-screen dock camera is up. Other plugins can use it to hand over a theme
(`/dock theme auto`).

## Changes

**1.3.6**
- **Docking Control:** rewritten dialogue. Lines are built from parts and follow how the docking goes, you read calls
  back, and Control assigns berth names instead of reading out connector block names. The Belter creole is corrected,
  and Mars and Earth stations have their own manner.
- **Second screen:** the Docking Assist can open in its own window on another monitor (settings, 2nd Screen tab). Off by
  default.

**1.3.5**
- **Dock camera:** `/dock on` while a camera block has the view (picked by you, or assigned to the Remote Control you
  took) now asks you to leave that view first. Before, the dock camera turned on and straight off again.
- `/dock offset` on foot says a Remote Control works too.

**1.3.4**
- **Remote Control:** the dock camera, PiP, guidance, steering, dampener and Docking Assist screens work while you fly
  a ship through a Remote Control block
  ([#2](https://github.com/DrummDrumm/ProtogenDockingSolutions/issues/2)).
- A Discord button in the settings window, and the Protogen Systems Discord link in the Help tab.

**1.3.3**
- **Turn cue** and a **Look** tab in the settings, with a new *Sleek* style, and a whole-HUD preview where the PiP can
  be dragged and resized.
- **Shared HUD areas:** other Protogen Systems plugins can see where the PiP and the Control panel are, move them and set
  their background opacity.
- **Out of the way:** the PiP, the dock camera's overlay and the Control panel hide under menus, settings windows and
  full-screen star maps. The PiP moves to the nearest free spot while another plugin's window (Target View...) is up
  where it is set.
- Fix: skybox changers (Drydock's grey sky, for example) work again on .NET 10.
- **Docking Control:** air-traffic-control style radio calls for your own docking (request, approval with your berth,
  reduce speed, go around, cleared to dock, docked, departure cleared), in a small HUD panel. Off by default; flavour only, sends nothing.
  Several wordings per call, and a Belter voice (auto at Belt stations).

**1.3.2**
- Settings window: each slider makes room for its longest value, so *Until out of range* (Dampener pause after
  undocking) and *Never (keep up)* (Views off after docking) stay in their own column instead of running into the
  next one.
- Removed unused code from the LCD camera feed's drawing. Nothing changes in game.

## Building

```
dotnet build ClientPlugin/ClientPlugin.csproj -c Release -f net10.0
dotnet run --project Tests -c Release
```

The PiP needs the renderer's internal types: `VRage.Render` and `VRage.Render11` are publicized at build time
(Krafs.Publicizer), and SharpDX is referenced from the game's Bin64.

`Shared/` holds the docking maths, drawing, PiP layout and presets, free of game types, so the tests compile it too. The tests write
preview pictures to `Tests/` (not committed; the README uses copies in `docs/images`, updated by hand when a picture really changes).

## After a game update: auto-rebuild

The auto-rebuild script is `Protogen Systems\Plugin-Legacy\Tools\Update-AfterGameUpdate.ps1` (see its README,
"After a game update"). It rebuilds and redeploys both plugins when Steam updates the game, and first checks that
everything this plugin patches still exists in the new game DLLs. That list is `Protogen Systems\Plugin-Legacy\Tools\HookCheck\hooks.txt`:
add to it when adding a patch here.

## Releasing

How to release an update to PluginHub, and the `Release-PluginHub.ps1` script that does it: [RELEASING.md](RELEASING.md).

## Disclaimer

Protogen Systems is an unofficial fan project. I made these plugins for my own personal use on the Sigma Draconis
Expanse 2 server; they are free, and anyone is welcome to use and enjoy them. The name is a nod to *The Expanse*.
This project is not affiliated with, endorsed by or sponsored by the creators or rights holders of *The Expanse*,
Keen Software House (Space Engineers), or the Sigma Draconis server. All trademarks belong to their respective owners.
