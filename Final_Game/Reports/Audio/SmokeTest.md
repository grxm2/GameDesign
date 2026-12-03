# Audio smoke test

## Main menu
- [x] GameAudio booted itself and survives into the menu
- [x] mixer group Master found
- [x] mixer group Music found
- [x] mixer group Ambience found
- [x] mixer group SFX found
- [x] mixer group UI found
- [x] SFX slider 0.5 → SFXVolume -12.04 dB (expect -12.04)
- [x] Music slider 0 → -80.0 dB (silent)
- [x] settings panel has Volume / Music / Effects sliders
- [x] Music slider drives the Music bus
- [x] Effects slider drives the SFX bus (-15.9 dB)
- [x] Volume slider drives the Master bus (AudioListener.volume left at 1)
- [x] menu click plays through the UI group
- [x] SoundBank id 'stage.clear' plays through SFX
- [x] ambience bed 'amb.bed.sky' is playing on the Ambience bus (now: amb.bed.sky)
- [x] music 'music.menu' is playing on the Music bus (now: music.menu, MUS_Menu)
- [x] music streams from disk (Vorbis) — Streaming
- [x] footsteps decompress on load (ADPCM) — DecompressOnLoad/ADPCM
- [x] ambience beds stay compressed in memory (Vorbis) — CompressedInMemory
- [x] every clip follows the import policy (0 off)
- [x] loudness: 68 sounds sit on their targets (±1.5 dB)
- [x] all 65 phase-2/3/4 sounds are in the SoundBank and play
- [x] ui.hover plays through the UI group
- [x] cooldown: a second ui.hover straight after is skipped
- [x] every AudioSource in the menu is routed to a mixer group (0 unrouted)
- [x] surface names classify as expected (plank=wood, flagstones=stone, sand, light bridge=crystal, terrain=by colour)

## Stage 1
- [x] Stage 1 has both players (2)
- [x] every player got CharacterAudio (2/2)
  - standing on: Player: Grass, Player: Grass
- [x] found Ember (Height ability)
- [x] Ember shrinking plays ability.shrink
- [x] ambience bed 'amb.bed.forest' is playing on the Ambience bus (now: amb.bed.forest)
- [x] music 'music.stage1' is playing on the Music bus (now: music.stage1, MUS_Stage1_Forest)
- [x] Stage 1 has its HUD (pause menu)
- [x] pause menu muffles the music (cutoff 650 Hz, volume 0.28 → 0.17)
- [x] puzzle.solve ducks the music (gain 0.50)

## Stage 2
- [x] ambience bed 'amb.bed.ruins' is playing on the Ambience bus (now: amb.bed.ruins)
- [x] music 'music.stage2' is playing on the Music bus (now: music.stage2, MUS_Stage2_Ruins)
- [x] sandstorm got its looping sound emitter
- [x] every wind causeway has a wind loop (1/1)

## Stage 3
- [x] ambience bed 'amb.bed.sanctuary' is playing on the Ambience bus (now: amb.bed.sanctuary)
- [x] music 'music.stage3' is playing on the Music bus (now: music.stage3, MUS_Stage3_Sanctuary)
- [x] Sanctuary has its lightning storm
- [x] thunder rolls in after a lightning strike (after 213 frames)
- [x] stage clear plays its stinger on the Music bus
- [x] stage clear fades the stage music out (level 0.34)

45/45 passed
