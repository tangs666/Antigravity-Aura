---
name: aura-control
description: Control the local Antigravity Aura opening animation and dynamic wallpaper companion app (switch themes, adjust opacity/volume, replay intro, set custom GIF/MP4/image wallpaper or subtitles, toggle on/off).
---

# Antigravity Aura Control

Use the bundled MCP tools `aura_status` and `aura_control` (from the `antigravity-aura` plugin) to inspect and control the local Antigravity Aura companion app:
- `replay_intro`: replay the opening animation immediately
- `set_theme`: `"crimson"` | `"twinstars"` | `"aurora"` | `"moonlight"`
- `set_opacity`: `value` in `0.0..0.65`
- `set_effect_level`: `level` in `1..4` (`1`=Calm, `2`=Medium, `3`=High, `4`=Extra High)
- `set_piggy`: `enabled` (bool), `x` (`0.05..0.95`), `y` (`0.05..0.95`)
- `reset_piggy`: reset the interactive chibi piggy back to default position
- `set_custom_wallpaper` / `set_custom_intro`: local `.gif` / `.mp4` / `.png` / `.jpg` path
- `set_subtitles`: `subtitle1`, `subtitle2`
- `show_panel` / `quit`
