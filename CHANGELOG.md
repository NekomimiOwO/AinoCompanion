# Changelog

## 1.0.7

**Upgrading from 1.0.3?** Update everyone in the lobby together. Ai-Chan now uses the game's Photon connection. You can remove REPO SteamNetworking Lib if no other mod in your profile needs it.

- Reduced movement data while keeping full position precision and up to 20 updates per second. An update uses 37 bytes before Photon framing, or 41 while carrying something.
- Improved playback after packet loss and bursts. The client can catch up by up to 10%. Idle updates continue every 1.5 seconds.
- Let clients recover a carried item or player that loaded late. Older updates can no longer undo a newer pickup or release.
- Added checks for invalid transforms, owner changes and network settings. The network profiler now counts the actual movement payload.
- The in-game network shadow and remote clients now use the same playback code.

## 1.0.6

- Restored the PhotonTransformView required by grab physics and updated the shop spawn hook.
- Added a compatibility fix for GenshinImpactOverhaul_REPO 2.0.5's extraction emojis with the current TextMeshPro API.

## 1.0.5

- Moved multiplayer synchronization to Photon PUN and removed the Steam networking dependency.
- Added spawn retries and periodic idle updates.

## 1.0.4

- Ported the mod to Unity 6 and R.E.P.O. 0.5.4.
- Updated MenuLib to 2.6.3 and REPOConfig to 1.3.0 under REPOModding.
- Tried the FreyritTeam Steam networking update before switching to Photon in 1.0.5.

## 1.0.3

- Restored F5 owner switching and made `aino go` use the owner's view.
- Improved multiplayer rotation, door opening and movement smoothing.
- Added the option to carry fallen players' heads, client follow preference messages and the REPOConfig dependency.

## 1.0.2

- Corrected the documented network update rate.

## 1.0.1

- Improved cart collisions, grab rotation, door opening and recovery after falls.
- Added navigation, jump and door debug rays. Translated more logs into English.

## 1.0.0

- First release of Ai-Chan Companion.
