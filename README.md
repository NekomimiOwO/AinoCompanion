# Ai-Chan Companion

Aino joins your crew in **R.E.P.O.** Give her a valuable and she'll look for the cart. Hold a teammate who has fallen over and she'll give them a ride. She follows one player at a time, can open doors, and always appreciates a headpat.

[Thunderstore listing](https://thunderstore.io/c/repo/p/MarceloOwO/AiChanCompanion/) · [Earlier gameplay video](https://youtu.be/xXLUuVCpgSU) · [Changelog](CHANGELOG.md) · [Feedback form](https://docs.google.com/forms/d/e/1FAIpQLScmZjEb3weX5crLXjnJZaA0WBDP47EC4TETDK8DDkSCmK28fw/viewform?usp=dialog)

**Source version 1.0.7 · R.E.P.O. 0.5.4 · Unity 6**

This guide covers the source in this repository. The version on Thunderstore may differ. For multiplayer, use 1.0.7 on the host and every client. Older versions cannot synchronize with this build.

[Install](#installation) · [Controls](#controls) · [Commands](#chat-commands) · [Settings](#configuration) · [Multiplayer](#multiplayer) · [Troubleshooting](#troubleshooting) · [Build](#building-from-source)

## Installation

1. Choose your R.E.P.O. profile in r2modman or Thunderstore Mod Manager. Install the four dependencies below.
2. To use this source version, [build the plugin](#building-from-source) and copy `AiChanCompanion.dll` into the profile's `BepInEx/plugins/AiChanCompanion` directory. If you use the manager's **AiChanCompanion** listing by **MarceloOwO** instead, check the listed version.
3. Keep only one copy of the plugin in your profile. An old manual DLL can conflict with a manager installation.
4. Launch R.E.P.O. through the profile. Aino appears in levels and in the shop. Open **REPOConfig** to change keys or settings.

| Dependency | Version for 1.0.7 | Purpose |
| --- | --- | --- |
| [BepInExPack](https://thunderstore.io/c/repo/p/BepInEx/BepInExPack/) | 5.4.2305 | Loads the plugin and supplies Harmony. |
| [GenshinImpactOverhaul_REPO](https://thunderstore.io/c/repo/p/GoblinKingShmee/GenshinImpactOverhaul_REPO/) | 2.0.5 | Supplies Aino's model. Keep the mod enabled even if you turn off enemy replacements. |
| [MenuLib](https://thunderstore.io/c/repo/p/REPOModding/MenuLib/) | 2.6.3 | Provides menu support. |
| [REPOConfig](https://thunderstore.io/c/repo/p/REPOModding/REPOConfig/) | 1.3.0 | Exposes the settings in game. |

**Upgrading from 1.0.3**

The companion now uses the game's Photon connection. If nothing else in your profile needs REPO SteamNetworking Lib, you can remove it. Use the REPOModding editions of MenuLib and REPOConfig. Their internal plugin IDs stayed the same when the packages moved.

## Controls

| Default | Action | How to use it |
| --- | --- | --- |
| **E** | Pet Aino | Look at her from within 3 m. There's a one-second cooldown. |
| **R** | Hand over an item | Hold an eligible item and stand within 3.5 m of Aino. |
| **R** | Help a teammate | Hold a tumbling player near Aino and press R. |
| **R** | Ask for a ride | If you're tumbling near her, press R with empty hands. |
| **F5** | Pass ownership | The player Aino follows can pass her to another active player. |

### Following and movement

Aino starts by following a nearby player. In multiplayer she normally switches every three minutes, giving priority to teammates she hasn't followed in that level. The player she follows is the **owner**. The **host** runs the simulation and can be a different player.

Aino uses the level's NavMesh where possible. She can try doors, jump onto ledges and follow recent positions of her owner when a direct path is blocked. Outside the NavMesh she can probe several directions for a clear path. You can pick her up and put her back on a clear patch of floor if she gets stuck.

### Deliveries and rescues

- **In a level**, Aino looks for a cart. If there's no suitable cart, she can use an available extraction point. In the **shop**, she uses the shop's extraction point.
- **Items** must be eligible valuables or items. Aino cannot carry the cart or herself. The default mass limit is 3. The item must be within 4.5 m of her, separately from the player's 3.5 m interaction range.
- **Shared grabs** can be released when Aino takes an item, even if several players are holding it. Check with your teammates before handing it over.
- **Rescues** last while the player is tumbling. Carrying a dead player's head is a separate option under Interaction.
- If a delivery destination becomes unavailable, Aino may drop the load at her feet. The owner can use `aino drop` to end a delivery.

## Chat commands

Use one short command per message. Start with `aino`, `ai-chan`, `aichan` or `pet`. Commands ignore case and match words inside messages, so ordinary conversation can also trigger them. In singleplayer you need a way to send in-game chat messages.

| Who | Example | Other spellings | Result |
| --- | --- | --- | --- |
| Anyone | `aino help` | `commands`, `ajuda` | Show a short command list locally. |
| Anyone | `aino net` | `rede` | Write local network statistics to the BepInEx log. |
| Anyone | `aino jump` | `pula`, `pule` | Ask Aino to jump. |
| Owner | `aino come` | `here`, `vem`, `aqui` | Call her closer. |
| Owner | `aino away` | `sai`, `longe` | Ask her to move away briefly. |
| Owner | `aino go 4` | `walk`, `vai`, `anda` | Send her toward the ground ahead of you. Defaults to 4 m, with a range of 0.5–20 m. |
| Owner | `aino stop` | `para`, `fica` | Cancel a manual destination or a pending countdown. |
| Owner | `aino drop` | `release`, `solta`, `larga` | Put down the item or player she's carrying. |
| Owner | `aino switch` | `pass`, `leave`, `troca` | Pass ownership, like F5. |
| Owner | `aino play dead` | `dead`, `morta`, `deita` | Play dead for six seconds. |
| Owner | `aino small` | `mini`, `pequena` | Set half size. |
| Owner | `aino normal` | `padrao` | Restore normal size. |
| Owner | `aino big` | `grande`, `gigante` | Set 1.8× size. |
| Owner | `aino size 1.2` | `tamanho` | Choose a scale from 0.1× to 5×. |
| Owner | `aino explode 5` | `exploda`, `kaboom` | Optional in-game command, disabled by default. A supplied countdown is limited to 1–30 seconds. |

For `go`, the host uses its camera for a local owner and the remote owner's synchronized head or body direction for a client. A remote player's aim can be approximate.

## Configuration

Open **REPOConfig** or edit `BepInEx/config/com.neko3004.aichancompanion.cfg` in the profile after the first run. In multiplayer, the host runs navigation, deliveries and physics. Clients can set their own controls, audio and playback options.

- **Following too closely?** Adjust the host's *Follow Range (Start)* and *Stopping Distance(Stop)* together. Aino starts following when she moves outside the first distance and stops inside the second. Keep the stop distance at or below the start distance. A recall or an elevated owner can temporarily change these thresholds.
- **Movement looks uneven on a client?** Start with snapshot interpolation enabled and a 100 ms buffer. Try 150–200 ms for a connection with irregular delays. A larger buffer adds visible delay. On a stable connection, 50 ms is the lowest setting.
- **Performance drops off the NavMesh?** Lower *Ghost Probe Rays* or increase *Ghost Probe Update Interval*. These settings control obstacle searches. *Network Shadow* is a separate visual debugging option.
- **Changing the keys?** Use Unity key names such as `R` or `F5`. Rebind the action if another mod uses the same key.

<details>
<summary>All 48 settings, defaults and allowed ranges</summary>

The names below match the configuration file, including its spelling. Distances are in metres, time values in seconds unless the name specifies minutes or milliseconds. The volume and packet loss controls use a 0–100 scale.

| Section | Setting | Default | Range or input |
| --- | --- | --- | --- |
| Controls | `Give Item Key` | `R` | Key name |
| Controls | `Pet Key` | `E` | Key name |
| Controls | `Switch Owner Key` | `F5` | Key name |
| Interaction | `Enable Carrying Dead Players` | `true` | On / off |
| Interaction | `Max Carried Mass` | `3` | 0.5–20 |
| Interaction | `Enable Door Opening` | `true` | On / off |
| Interaction | `Inherit Pet Scale On Carry` | `false` | On / off |
| Movement | `Speed` | `3.5` | 1–10 |
| Movement | `Carry Speed` | `3.5` | 1–10 |
| Movement | `Auto Jump Stuck Delay` | `1` | 0.5–5 |
| Movement | `Follow Range (Start)` | `2` | 0.5–10 |
| Movement | `Stopping Distance(Stop)` | `2` | 0.1–10 |
| Movement | `Min Jump Obstacle Height` | `0.75` | 0.35–2.5 |
| Movement | `Max Jump Obstacle Height` | `3.5` | 1.5–8 |
| Delivery | `CartApproachDistance` | `1.6` | 0.5–4 |
| Delivery | `CartDropDistance` | `1.8` | 0.5–5 |
| Delivery | `ShopDropDistance` | `1.2` | 0.5–4 |
| Delivery | `GiveItemDistance` | `4.5` | 2–8 |
| Physics | `Body Mass` | `1.5` | 0.2–10 |
| Physics | `Knockdown Impact Resistance` | `3.5` | 0.5–10 |
| Physics | `Stand Up Delay` | `2` | 0–10 |
| Physics | `Angular Drag` | `0.5` | 0–10 |
| Audio | `Volume` | `50` | 0–100 |
| Multiplayer | `Owner Switch Interval (Minutes)` | `3` | 2–10 |
| Multiplayer | `Enable Adaptive Interpolation` | `true` | On / off |
| Multiplayer | `Enable Anti-Flick Rotation` | `true` | On / off |
| Multiplayer | `Enable Snapshot Interpolation` | `true` | On / off |
| Multiplayer | `Snapshot Buffer (ms)` | `100` | 50–500 |
| Performance | `Enable Ghost Probing` | `true` | On / off |
| Performance | `Ghost Probe Distance` | `2.5` | 1–5 |
| Performance | `Ghost Probe Update Interval` | `0.1` | 0.02–0.5 |
| Performance | `Ghost Probe Rays` | `7` | 1–12 |
| Performance | `Enable Debug Rays` | `false` | On / off |
| Performance | `Debug Rays Fade Time` | `0.25` | 0.05–5 |
| Performance | `Debug Breadcrumbs Fade Time` | `0.15` | 0.05–5 |
| Logs | `Enable Debug Logs` | `true` | On / off |
| Logs | `Enable State Transition Logs` | `false` | On / off |
| Logs | `Enable NavMesh Transition Logs` | `false` | On / off |
| Logs | `Enable Carry Logs(will spam console when carry)` | `false` | On / off |
| Experimental | `Shadow Simulated Jitter (ms)` | `20` | 0–200 |
| Experimental | `Enable Network Shadow (Ghost Debugger)` | `false` | On / off |
| Experimental | `Shadow Simulated Ping (ms)` | `50` | 0–100 |
| Experimental | `Shadow Packet Loss (%)` | `5` | 0–100 |
| Commands | `Enable Explode Command` | `false` | On / off |
| Explosion | `Player Damage` | `10` | 0–200 |
| Explosion | `Enemy Damage` | `50` | 0–500 |
| Explosion | `Explosion Radius` | `1.2` | 0.5–10 |
| Explosion | `Explosion Force Multp. (if too high damage is not applied far away)` | `1` | 0.5–10 |

The NavMesh transition log switch is present in the configuration but has no active reader in 1.0.7. The carry log can produce many entries. Enable it only while reproducing a delivery issue.

</details>

## Multiplayer

The **Master Client** creates Aino and simulates her movement. Remote clients use the same Photon view ID and keep her local rigidbody kinematic. A client entering a level or shop requests a spawn if Aino is missing, retrying every two seconds for up to 35 seconds.

**Follow distance in 1.0.7**

Each client sends its start and stop distances to the host. The host validates and stores them, but the current navigation code still reads the host's settings. Changing a client's distances alone won't change how Aino follows that player.

### How movement stays in sync

- The host sends up to **20 updates per second** when another player is present. Each update stands on its own. It has the pet and owner IDs, timing, state, full-precision position and a compact rotation.
- The movement payload is **37 bytes**, or **41 bytes** with a carried target. These numbers exclude Photon framing, network headers and traffic to additional players.
- When Aino stops, the host briefly repeats the final pose, then sends an idle update every **1.5 seconds**. Turning, moving, changing owner or picking something up can wake the sender early.
- Clients play updates in host time order. A burst can speed playback up by at most 10%. The buffer holds up to 20 samples and drops the oldest on overflow. The first pose and corrections over 12 m apply immediately.
- With snapshot interpolation disabled, clients smooth toward the latest pose. In this mode adaptive interpolation adjusts smoothing to arrival intervals. Anti-flick rotation limits sudden turns over 100 degrees.

### Network checks in 1.0.7

- [x] Reject malformed movement data, invalid positions and degenerate rotations before applying them.
- [x] Include the carried target in movement updates. If a player or item loads late, the client retries on a newer update.
- [x] Keep periodic idle updates and discard duplicate or older movement samples.
- [x] Use unreliable Photon events for movement and reliable events for spawn, pickup, release, preferences and other actions. A shared clock prevents an older pickup or release from overriding a newer one.
- [x] Check the sender of host updates and owner-switch requests. Validate follow distances and scale changes.
- [x] Rate-limit diagnostic logs for missing views, invalid packets and buffer overflow.

The network checks above describe the code in this version. Offline tests covered packet sizes, malformed updates, simulated loss, bursts and carry event ordering. A real multiplayer session is still needed to evaluate visual smoothness with this build.

### Diagnostics

- `aino net` prints movement payload totals and recent upload/download rates to the local BepInEx log. It excludes discrete events, server forwarding and unrelated game traffic.
- **Network Shadow** creates a second visual for local testing. It uses the same playback code as a remote client. Adjust the simulated delay, jitter and packet loss to compare it with Aino.
- **Debug Rays** can show the navigation path, obstacle probes, recent positions and jump checks. Turn them off when you're done.
- For connection problems, look for `[AiNet]` in `BepInEx/LogOutput.log`. Disable debug logging if you no longer need diagnostics.

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| Aino never appears | Check the profile for the four dependencies and the `Ai-Chan Companion v1.0.7` startup message. The model comes from GenshinImpactOverhaul_REPO. |
| Only the host sees her | Confirm every player is using 1.0.7 and check for an older manual DLL alongside the manager install. Compare the host and client `[AiNet]` messages. |
| She refuses an item | Check the player's distance, the item's distance and mass, and whether a cart or usable extraction point is available. She can only take one load at a time. |
| F5 does nothing | Only the current owner can pass Aino, and another active player must be present. Try `aino switch` to rule out a key conflict. |
| She gets stuck near furniture | Pick her up, place her on clear ground and try `aino come`. Shop tables and areas outside the NavMesh can still cause trouble. |
| An extraction point reports a TextMeshPro error | Check the exact overhaul version and the first exception in the log. The compatibility fix here targets GenshinImpactOverhaul_REPO 2.0.5's emoji patch. |

Earlier builds also had reports of an item remaining in Aino's hands after it broke. If you see this again, please include the item name in your report.

[Open an issue](https://github.com/NekomimiOwO/AinoCompanion/issues) or use the [feedback form](https://docs.google.com/forms/d/e/1FAIpQLScmZjEb3weX5crLXjnJZaA0WBDP47EC4TETDK8DDkSCmK28fw/viewform?usp=dialog). Include the game and mod versions, level or shop, whether you were the host or a client, and the steps that led to the problem. Remove player IDs, lobby IDs and personal paths before sharing log excerpts. You can also reach me on Discord as **nekomimiowo**.

## Building from source

The plugin targets `netstandard2.1`. Use a recent .NET SDK, the installed game's managed assemblies, and a BepInEx profile with the dependencies listed above. The Unity editor is unnecessary for this C# build.

Run this from the repository root in PowerShell. Adjust both paths for your installation.

```powershell
$game = 'C:\Program Files (x86)\Steam\steamapps\common\REPO'
$loader = Join-Path $env:APPDATA 'r2modmanPlus-local\REPO\profiles\New\BepInEx'
dotnet build .\ElsaPetMod.csproj -c Release -t:Rebuild "-p:GameDir=$game" "-p:BepInExDir=$loader" -p:DebugType=None -p:DebugSymbols=false
```

The output is `bin/Release/netstandard2.1/AiChanCompanion.dll`. The plugin GUID is `com.neko3004.aichancompanion`. The project references the game and mod assemblies from your installation. The source tree contains no compiled plugin or game assets.

<details>
<summary>Where to find each system in the source</summary>

| System | Files |
| --- | --- |
| Loading, prefab setup and shop compatibility | [Plugin](Plugin.cs), [PetSpawner](PetSpawner.cs), [GenshinEmojiCompatibility](GenshinEmojiCompatibility.cs) |
| Movement, physics and recovery | [Controller](PetCompanionController.cs), [Navigation](PetCompanionController.Navigation.cs) |
| Keys, commands, petting and delivery | [Input](PetInteraction.cs), [Chat](PetCompanionController.Chat.cs), [Interactions](PetCompanionController.Interactions.cs), [Delivery](PetCompanionController.Delivery.cs) |
| Settings, sounds and optional effects | [PetSettings](PetSettings.cs), [AiChanAudio](AiChanAudio.cs), [Explosion](PetCompanionController.Explosion.cs) |
| Photon events, permissions and state | [PetPhotonNetwork](PetPhotonNetwork.cs), [PetNetworkBridge](PetNetworkBridge.cs), [PetSnapshot](PetSnapshot.cs) |
| Timing and remote playback | [SnapshotCadence](SnapshotCadence.cs), [SnapshotTimeline](SnapshotTimeline.cs), [NetworkInterpolation](NetworkInterpolation.cs) |
| Local diagnostics | [NetworkShadowDebugger](NetworkShadowDebugger.cs), [PetNetworkProfiler](PetNetworkProfiler.cs) |

</details>

## Credits and license

I made this mod because I wanted Aino along for the run. Thanks to **GoblinKingShmee** for giving me permission to load Aino through GenshinImpactOverhaul_REPO, and to **Woolfy** for spending hours testing multiplayer with me. Thanks also to the teams behind R.E.P.O., BepInEx, Harmony, UnityExplorer and the REPOModding libraries.

I used AI tools extensively to write and refactor the C# code. I designed the companion's behavior, set the requirements and tested the iterations.

The original code is © 2026 MarceloOwO and licensed under [CC BY-NC 4.0](LICENSE). Aino and the related assets belong to HoYoverse. This plugin loads the model from GenshinImpactOverhaul_REPO at runtime. The code license does not cover those assets.

Give Aino a headpat for me! /ᐠ - ˕ -マ
