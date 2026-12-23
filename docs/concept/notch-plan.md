# Our notch: the plan, version 3

No app code has been written. This goes with `notch-concept-v3.mp4`.

**Direction:** stay very close to the notch in the recording. Same layout, same icon tabs, same features. Version 3 keeps every feature from version 2 and only raises the finish.

## Kept from his notch

- Black panel hanging from the top edge, with inward curves at the edge and large round bottom corners.
- At rest: album art on the left, visualizer on the right.
- Hover to open. The width stays the same and the height fits the tab.
- A row of icons with no names, a small dot under the active one, and a divider before settings.

## The 11 tabs

| Icon | Tab | What is in it |
|---|---|---|
| Note | Music | Art, title, artist, playback buttons, wavy progress bar you can drag, volume, album-colour background |
| Globe | Sites | Coloured site tiles, Add a site |
| Bell | Notifications | List with icon and time, scroll for more, Clear all |
| Bubble | Chat overlay | Start and stop, live messages, viewer count |
| Folder | Shelf | Files, Send to phone, save, share, delete |
| Clipboard | Clipboard | History cards; filters for All, Text, Links, Images, Files, Snippets |
| Squares | Widgets | Clock and second city, to-dos, weather, batteries, reminder button |
| Sliders | Quick settings | Brightness, volume, Wi-Fi, Bluetooth, Night light, Focus, Mute, battery, power mode |
| Dots | Capture | Screenshot, Snip, Record, app shortcuts |
| Headphones | Calls | Mic mute with live level, next meeting, Join, speaker and mic tests, camera check |
| Gear | Settings | See below |

**Settings:** Shape (Notch, Island), Surface (Black, Graphite, Rosé, Lavender, Peach, Sakura), Progress bar (Wave, Pixels, Comet, Song shape, Simple, Hearts), Visualizer (Pixels, Bars), Background (Album colours, Plain).

## Changed or added

- Settings open inside the notch with a live preview, so no window covers it.
- Album art grows from the pill into the card, and tabs overlap as they change, so the panel does not go empty.
- The art and visualizer stay in the corners on every tab except Music, where the art fills the card.
- The notch stretches towards a file dragged near it, then takes it to the shelf.
- A timer splits off as a small drop, then returns as an alert.

The app needs its own name, logo and artwork. His name and logo are not used.

## Visual style

- **Body:** near-black with a slight lift towards the bottom, a thin lit edge, and a soft shadow with a hint of the accent colour.
- **Cards:** gentle top-to-bottom shading with a fine highlight along the top edge.
- **Hover:** a soft light follows the cursor across cards and icons.
- **Active tab:** a rounded highlight slides from icon to icon, with an accent dot below.
- **Tab changes:** old content slides and blurs out while the new content comes in, one card after another.
- **Music:** blurred album colours behind the card, a shadow under the art, and a glow on the progress bar.
- **Performance:** blur, glow and hover light are the costly parts. Measure them on an ordinary laptop, and turn them down on battery.

## How it would be built

**Recommended: C# and WPF on .NET, packaged as MSIX.** Reading other apps' notifications needs a packaged app and the user's permission.

| Part | Windows feature |
|---|---|
| Music | System media transport controls session API |
| Visualizer, mic level | WASAPI |
| Notifications | UserNotificationListener |
| Clipboard | Clipboard change listener, with our own history |
| Screenshot, recording | Windows Graphics Capture |
| Volume | Core Audio |
| Brightness | WMI for laptop screens, DDC/CI for monitors |
| Shelf | OLE drag and drop |

**To test early**
- Night light and Focus have no simple official switch for apps. They may have to open the Settings page.
- Some monitors do not accept brightness commands.
- Chat overlay needs a connection to a streaming service such as Twitch or YouTube.
- Send to phone needs a companion page or an existing sharing service.
- Meetings need a calendar sign-in.
- Clipboard history must skip passwords.
- The notch must hide for full-screen games and video.

## Build order

1. Empty notch: shape, motion, hover, icon row, full-screen hiding, multiple monitors.
2. Music and visualizer.
3. Settings with all styles.
4. Quick settings and widgets.
5. Shelf and clipboard.
6. Sites, capture and app shortcuts.
7. Notifications and calls.
8. Timer drop, chat overlay, send to phone.
9. Start with Windows, installer.

Each step ends with something you can run and judge.
