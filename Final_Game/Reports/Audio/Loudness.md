# Loudness pass

Level = loudest 400 ms of the clip (dBFS, low end trimmed), averaged over variations. Result = level + bank volume.

| sound | bus | clip level | target | volume before | volume after | result | note |
|---|---|---|---|---|---|---|---|
| ui.click | UI | -19.7 | -26 | 0.48 | 0.48 | -26.0 |  |
| stage.clear | SFX | -15.3 | -19 | 0.65 | 0.65 | -19.0 |  |
| pickup | SFX | -19.8 | -23 | 0.69 | 0.69 | -23.0 |  |
| door.unlock | SFX | -19.1 | -23 | 0.64 | 0.64 | -23.0 |  |
| door.rumble | SFX | -18.4 | -23 | 0.59 | 0.59 | -23.0 |  |
| door.thud | SFX | -21.5 | -23 | 0.85 | 0.85 | -23.0 |  |
| vine.grow | SFX | -21.0 | -24 | 0.71 | 0.71 | -24.0 |  |
| step.grass | SFX | -22.3 | -32 | 0.33 | 0.33 | -32.0 |  |
| step.stone | SFX | -26.6 | -32 | 0.53 | 0.53 | -32.0 |  |
| step.wood | SFX | -25.6 | -32 | 0.48 | 0.48 | -32.0 |  |
| step.sand | SFX | -22.3 | -32 | 0.33 | 0.33 | -32.0 |  |
| step.crystal | SFX | -26.3 | -32 | 0.52 | 0.52 | -32.0 |  |
| jump | SFX | -25.0 | -28 | 0.71 | 0.71 | -28.0 |  |
| land | SFX | -20.6 | -28 | 0.43 | 0.43 | -28.0 |  |
| ability.grow | SFX | -21.7 | -24 | 0.77 | 0.77 | -24.0 |  |
| ability.shrink | SFX | -17.8 | -24 | 0.49 | 0.49 | -24.0 |  |
| ability.heavy | SFX | -20.8 | -24 | 0.69 | 0.69 | -24.0 |  |
| ability.light | SFX | -17.3 | -24 | 0.46 | 0.46 | -24.0 |  |
| ability.normal | SFX | -23.4 | -24 | 0.93 | 0.93 | -24.0 |  |
| ability.blocked | SFX | -19.3 | -24 | 0.58 | 0.58 | -24.0 |  |
| plate.down | SFX | -20.0 | -26 | 0.50 | 0.50 | -26.0 |  |
| plate.up | SFX | -20.0 | -26 | 0.50 | 0.50 | -26.0 |  |
| puzzle.solve | SFX | -15.3 | -19 | 0.65 | 0.65 | -19.0 |  |
| ui.hover | UI | -23.4 | -26 | 0.74 | 0.74 | -26.0 |  |
| amb.bird | Ambience | -16.5 | -32 | 0.17 | 0.17 | -32.0 |  |
| amb.leaves | Ambience | -18.7 | -32 | 0.22 | 0.22 | -32.0 |  |
| amb.knock | Ambience | -26.0 | -32 | 0.50 | 0.50 | -32.0 |  |
| amb.whistle | Ambience | -19.9 | -32 | 0.25 | 0.25 | -32.0 |  |
| amb.trickle | Ambience | -25.6 | -32 | 0.48 | 0.48 | -32.0 |  |
| amb.chime | Ambience | -17.8 | -32 | 0.19 | 0.19 | -32.0 |  |
| amb.thunder | Ambience | -17.0 | -22 | 0.56 | 0.56 | -22.0 |  |
| amb.bed.forest | Ambience | -21.1 | -35 | 0.20 | 0.20 | -35.0 |  |
| amb.bed.ruins | Ambience | -19.0 | -35 | 0.16 | 0.16 | -35.0 |  |
| amb.bed.sanctuary | Ambience | -19.6 | -35 | 0.17 | 0.17 | -35.0 |  |
| amb.bed.sky | Ambience | -19.5 | -35 | 0.17 | 0.17 | -35.0 |  |
| amb.loop.wind | Ambience | -18.2 | -38 | 0.10 | 0.10 | -38.0 |  |
| amb.loop.sandstorm | Ambience | -18.9 | -34 | 0.18 | 0.18 | -34.0 |  |
| music.menu | Music | -10.6 | -22 | 0.27 | 0.27 | -22.0 |  |
| music.training | Music | -11.1 | -22 | 0.28 | 0.28 | -22.1 |  |
| music.stage1 | Music | -11.1 | -22 | 0.29 | 0.29 | -22.0 |  |
| music.stage2 | Music | -16.9 | -22 | 0.55 | 0.55 | -22.0 |  |
| music.stage3 | Music | -12.0 | -22 | 0.31 | 0.31 | -22.0 |  |
| music.stage_clear | Music | -13.0 | -16 | 0.71 | 0.71 | -16.0 |  |
| music.final_clear | Music | -12.0 | -16 | 0.63 | 0.63 | -16.0 |  |
| vine.launch | SFX | -18.5 | -24 | 0.53 | 0.53 | -24.0 |  |
| vine.pop | SFX | -26.9 | -30 | 0.70 | 0.70 | -30.0 |  |
| wake.launch | SFX | -20.9 | -22 | 0.88 | 0.88 | -22.0 |  |
| wake.rumble | SFX | -18.6 | -22 | 0.67 | 0.67 | -22.0 |  |
| wake.whoosh | SFX | -18.0 | -22 | 0.63 | 0.63 | -22.0 |  |
| glyph.reader | SFX | -19.3 | -26 | 0.46 | 0.46 | -26.0 |  |
| glyph.right | SFX | -19.6 | -23 | 0.67 | 0.67 | -23.0 |  |
| glyph.wrong | SFX | -19.6 | -26 | 0.48 | 0.48 | -26.0 |  |
| mirror.turn | SFX | -24.0 | -25 | 0.89 | 0.89 | -25.0 |  |
| mushroom.slam | SFX | -19.8 | -22 | 0.78 | 0.78 | -22.0 |  |
| sand.pump | SFX | -18.8 | -22 | 0.69 | 0.69 | -22.0 |  |
| glass.shatter | SFX | -16.3 | -21 | 0.58 | 0.58 | -21.0 |  |
| glass.assemble | SFX | -17.8 | -23 | 0.55 | 0.55 | -23.0 |  |
| glass.ready | SFX | -20.5 | -23 | 0.75 | 0.75 | -23.0 |  |
| bridge.harden | SFX | -28.3 | -33 | 0.58 | 0.58 | -33.0 |  |
| segment.form | SFX | -22.7 | -28 | 0.55 | 0.55 | -28.0 |  |
| stone.roll | SFX | -19.3 | -24 | 0.58 | 0.58 | -24.0 |  |
| sunseal.winch | SFX | -15.7 | -22 | 0.48 | 0.48 | -22.0 |  |
| sunseal.knock | SFX | -20.1 | -25 | 0.57 | 0.57 | -25.0 |  |
| sunseal.ignite | SFX | -18.9 | -22 | 0.70 | 0.70 | -22.0 |  |
| sunseal.turn | SFX | -16.9 | -22 | 0.56 | 0.56 | -22.0 |  |
| stair.beacon | SFX | -16.0 | -23 | 0.45 | 0.45 | -23.0 |  |
| stair.assemble | SFX | -19.1 | -23 | 0.64 | 0.64 | -23.0 |  |
| stair.settle | SFX | -27.9 | -30 | 0.79 | 0.79 | -30.0 |  |
| button.down.s | SFX | -18.2 | -25 | 0.46 | 0.46 | -25.0 |  |
| button.down.m | SFX | -19.8 | -25 | 0.55 | 0.55 | -25.0 |  |
| button.down.l | SFX | -20.2 | -25 | 0.58 | 0.58 | -25.0 |  |
| button.up.s | SFX | -20.8 | -28 | 0.44 | 0.44 | -28.0 |  |
| button.up.m | SFX | -20.0 | -28 | 0.40 | 0.40 | -28.0 |  |
| button.up.l | SFX | -19.9 | -28 | 0.39 | 0.39 | -28.0 |  |
| button.nudge | SFX | -26.2 | -30 | 0.64 | 0.64 | -30.0 |  |
| foot.sizzle | SFX | -19.0 | -33 | 0.20 | 0.20 | -33.0 |  |
| foot.spark | SFX | -19.3 | -30 | 0.29 | 0.29 | -30.0 |  |
| brush.stroke | SFX | – | – | 0.70 | 0.70 | – | no target |
| brush.splat | SFX | – | – | 0.80 | 0.80 | – | no target |

79 sounds, 0 volumes changed, 0 too quiet at full volume.
