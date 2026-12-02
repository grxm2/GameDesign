# Stage 3 puzzle model audit

| Model | Ground gap (min / max, m) | Over void | Overlaps |
|---|---|---|---|
| Puzzle/WindStream | 0.00 / 0.00 | 2/5 | Streaks_1 100 %, Streaks_2 100 %, Streaks_3 100 %, Path 68 %, Path 51 % |
| Puzzle/WindStream_Calm/Streaks_1 | **0.23 / 0.23 FLOATING** | 2/5 | WindStream 100 %, Streaks_2 91 %, Streaks_3 33 % |
| Puzzle/WindStream_Calm/Streaks_2 | **0.18 / 0.18 FLOATING** | 2/5 | WindStream 100 %, Streaks_1 91 %, Streaks_3 93 % |
| Puzzle/WindStream_Calm/Streaks_3 | **0.27 / 0.27 FLOATING** | 1/5 | WindStream 100 %, Streaks_1 33 %, Streaks_2 93 % |
| Puzzle/WindPlate | -0.19 / -0.19 |  | Path 39 %, Path 100 % |
| Puzzle/WindHarp | -0.01 / 0.04 |  |  |
| Puzzle/ShadeBridge/Tile_0 | -0.14 / -0.14 | 4/5 | Tile_1 43 % |
| Puzzle/ShadeBridge/Tile_1 | - | yes | Tile_0 43 %, Tile_2 43 % |
| Puzzle/ShadeBridge/Tile_2 | - | yes | Tile_1 43 %, Tile_3 43 % |
| Puzzle/ShadeBridge/Tile_3 | - | yes | Tile_2 43 %, Tile_4 43 %, ShadowDisc 32 % |
| Puzzle/ShadeBridge/Tile_4 | - | yes | Tile_3 43 %, Tile_5 43 % |
| Puzzle/ShadeBridge/Tile_5 | - | yes | Tile_4 43 %, Tile_6 43 % |
| Puzzle/ShadeBridge/Tile_6 | - | yes | Tile_5 43 %, Path 40 % |
| Puzzle/ShadeBridge/ShadowDisc | 0.00 / 0.00 | 2/5 | Tile_3 32 % |
| Puzzle/MoonCrystal/Base | - | yes |  |
| Puzzle/MoonCrystal/CrystalSpin | - | yes | HaloSpin 46 % |
| Puzzle/MoonCrystal/HaloSpin | - | yes | CrystalSpin 46 % |
| Puzzle/Mirrors/Mirror_Crescent | 0.00 / 0.05 | 1/5 |  |
| Puzzle/Mirrors/CrescentPad | - | yes | Path 76 % |
| Puzzle/Mirrors/Mirror_Star | -0.01 / 0.02 |  |  |
| Puzzle/Mirrors/StarPad | -0.23 / -0.23 | 4/5 | Path 80 % |
| Puzzle/Mirrors/SunPerch | **2.96 / 3.06 FLOATING** | 2/5 |  |
| Puzzle/Updraft | -0.14 / 0.06 |  |  |
| Puzzle/VentPlate | -0.19 / -0.19 | 1/5 | Path 64 %, Path 87 %, Path 49 % |
| Puzzle/BeamReceiver | -0.05 / 0.00 |  |  |
| Puzzle/StarBeams/Beam_0 | -0.16 / -0.16 |  | Beam_1 100 %, Beam_2 100 %, Beam_3 100 %, Path 37 % |
| Puzzle/StarBeams/Beam_1 | -0.16 / -0.16 |  | Beam_0 100 %, Beam_2 100 %, Beam_3 100 %, Path 37 % |
| Puzzle/StarBeams/Beam_2 | -0.16 / -0.16 |  | Beam_0 100 %, Beam_1 100 %, Beam_3 100 %, Path 37 % |
| Puzzle/StarBeams/Beam_3 | -0.16 / -0.16 |  | Beam_0 100 %, Beam_1 100 %, Beam_2 100 %, Path 37 % |
| Puzzle/StarChart/Frame | 0.00 / 0.00 |  | ReadPlate_Base 37 %, Top 43 %, Icon_0_Crescent 100 %, Icon_0_Star 100 %, Icon_0_Sun 100 %, Icon_0_Wave 100 %, Icon_1_Crescent 100 %, Icon_1_Star 100 %, Icon_1_Sun 100 %, Icon_1_Wave 100 %, Icon_2_Crescent 100 %, Icon_2_Star 100 %, Icon_2_Sun 100 %, Icon_2_Wave 100 %, Icon_3_Crescent 100 %, Icon_3_Star 100 %, Icon_3_Sun 100 %, Icon_3_Wave 100 % |
| Puzzle/StarChart/ReadPlate_Base | 0.00 / 0.00 |  | Frame 37 %, Path 47 %, Path 55 % |
| Puzzle/StarChart/Top | **0.16 / 0.16 FLOATING** |  | Frame 43 % |
| Puzzle/StarChart/Icon_0_Crescent | **1.79 / 1.79 FLOATING** |  | Frame 100 %, Icon_0_Star 91 %, Icon_0_Sun 89 %, Icon_0_Wave 56 % |
| Puzzle/StarChart/Icon_0_Star | **1.81 / 1.81 FLOATING** |  | Frame 100 %, Icon_0_Crescent 91 %, Icon_0_Sun 96 %, Icon_0_Wave 100 % |
| Puzzle/StarChart/Icon_0_Sun | **1.80 / 1.80 FLOATING** |  | Frame 100 %, Icon_0_Crescent 89 %, Icon_0_Star 96 %, Icon_0_Wave 100 % |
| Puzzle/StarChart/Icon_0_Wave | **1.86 / 1.86 FLOATING** |  | Frame 100 %, Icon_0_Crescent 56 %, Icon_0_Star 100 %, Icon_0_Sun 100 % |
| Puzzle/StarChart/Icon_1_Crescent | **1.79 / 1.79 FLOATING** |  | Frame 100 %, Icon_1_Star 91 %, Icon_1_Sun 89 %, Icon_1_Wave 56 % |
| Puzzle/StarChart/Icon_1_Star | **1.81 / 1.81 FLOATING** |  | Frame 100 %, Icon_1_Crescent 91 %, Icon_1_Sun 96 %, Icon_1_Wave 100 % |
| Puzzle/StarChart/Icon_1_Sun | **1.80 / 1.80 FLOATING** |  | Frame 100 %, Icon_1_Crescent 89 %, Icon_1_Star 96 %, Icon_1_Wave 100 % |
| Puzzle/StarChart/Icon_1_Wave | **1.86 / 1.86 FLOATING** |  | Frame 100 %, Icon_1_Crescent 56 %, Icon_1_Star 100 %, Icon_1_Sun 100 % |
| Puzzle/StarChart/Icon_2_Crescent | **1.79 / 1.79 FLOATING** |  | Frame 100 %, Icon_2_Star 91 %, Icon_2_Sun 89 %, Icon_2_Wave 56 % |
| Puzzle/StarChart/Icon_2_Star | **1.81 / 1.81 FLOATING** |  | Frame 100 %, Icon_2_Crescent 91 %, Icon_2_Sun 96 %, Icon_2_Wave 100 % |
| Puzzle/StarChart/Icon_2_Sun | **1.80 / 1.80 FLOATING** |  | Frame 100 %, Icon_2_Crescent 89 %, Icon_2_Star 96 %, Icon_2_Wave 100 % |
| Puzzle/StarChart/Icon_2_Wave | **1.86 / 1.86 FLOATING** |  | Frame 100 %, Icon_2_Crescent 56 %, Icon_2_Star 100 %, Icon_2_Sun 100 % |
| Puzzle/StarChart/Icon_3_Crescent | **1.79 / 1.79 FLOATING** |  | Frame 100 %, Icon_3_Star 91 %, Icon_3_Sun 89 %, Icon_3_Wave 56 % |
| Puzzle/StarChart/Icon_3_Star | **1.81 / 1.81 FLOATING** |  | Frame 100 %, Icon_3_Crescent 91 %, Icon_3_Sun 96 %, Icon_3_Wave 100 % |
| Puzzle/StarChart/Icon_3_Sun | **1.80 / 1.80 FLOATING** |  | Frame 100 %, Icon_3_Crescent 89 %, Icon_3_Star 96 %, Icon_3_Wave 100 % |
| Puzzle/StarChart/Icon_3_Wave | **1.86 / 1.86 FLOATING** |  | Frame 100 %, Icon_3_Crescent 56 %, Icon_3_Star 100 %, Icon_3_Sun 100 % |
| Puzzle/GlyphTiles/Tile_Star | -0.16 / -0.16 |  | Path 34 % |
| Puzzle/GlyphTiles/Tile_Wave | -0.16 / -0.16 |  | Path 34 % |
| Puzzle/GlyphTiles/Tile_Crescent | -0.16 / -0.16 |  |  |
| Puzzle/GlyphTiles/Tile_Sun | -0.16 / -0.16 |  |  |
| Puzzle/StarWaygate/Frame | 0.00 / 0.00 |  | Star_1 100 %, Star_2 100 %, Star_3 100 %, Star_4 100 %, StarLit_1 100 %, StarLit_2 100 %, StarLit_3 100 %, StarLit_4 100 %, Surface 100 % |
| Puzzle/StarWaygate/Star_1 | **3.62 / 3.62 FLOATING** |  | Frame 100 %, StarLit_1 100 % |
| Puzzle/StarWaygate/Star_2 | - | yes | Frame 100 %, StarLit_2 100 % |
| Puzzle/StarWaygate/Star_3 | - | yes | Frame 100 %, StarLit_3 100 % |
| Puzzle/StarWaygate/Star_4 | **3.62 / 3.62 FLOATING** |  | Frame 100 %, StarLit_4 100 % |
| Puzzle/StarWaygate/StarLit_1 | **3.59 / 3.59 FLOATING** |  | Frame 100 %, Star_1 100 % |
| Puzzle/StarWaygate/StarLit_2 | - | yes | Frame 100 %, Star_2 100 % |
| Puzzle/StarWaygate/StarLit_3 | - | yes | Frame 100 %, Star_3 100 % |
| Puzzle/StarWaygate/StarLit_4 | **3.59 / 3.59 FLOATING** |  | Frame 100 %, Star_4 100 % |
| Puzzle/StarWaygate/Surface | **0.35 / 0.35 FLOATING** |  | Frame 100 % |
| Environment/Props/Path | -0.03 / -0.03 |  | Path 38 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 38 %, Path 46 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Beam_0 37 %, Beam_1 37 %, Beam_2 37 %, Beam_3 37 %, Path 46 %, Path 40 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 40 %, Path 42 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 42 %, Path 47 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 47 %, Path 41 % |
| Environment/Props/Path | -0.03 / -0.03 |  | WindStream 68 %, Path 41 %, WindCauseway 32 % |
| Environment/Props/Path | -0.03 / -0.03 |  | WindStream 51 %, WindCauseway 30 % |
| Environment/Props/Path | -0.04 / -0.04 |  |  |
| Environment/Props/Path | -0.04 / -0.04 |  |  |
| Environment/Props/Path | -0.04 / -0.04 |  | WindPlate 39 %, Path 42 %, Path 66 % |
| Environment/Props/Path | -0.03 / -0.03 |  | WindPlate 100 %, Path 42 % |
| Environment/Props/Path | -0.03 / -0.03 |  | Path 66 %, Path 42 % |
| Environment/Props/Path | -0.03 / -0.03 |  | Path 42 %, Path 41 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 41 %, Path 46 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 46 %, Path 47 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 47 %, Path 41 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 41 %, Path 45 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 45 %, Path 44 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 44 %, Path 39 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 39 %, Path 44 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 44 %, Path 43 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 43 %, Path 44 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 44 %, Path 43 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 43 %, Path 42 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 42 %, Path 42 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 42 %, Path 38 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 38 %, Path 40 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 40 %, Path 42 % |
| Environment/Props/Path | -0.03 / -0.03 |  | Path 42 %, Path 41 % |
| Environment/Props/Path | -0.03 / 0.02 | 1/5 | Path 41 % |
| Environment/Props/Path | -0.03 / -0.03 |  | Path 40 % |
| Environment/Props/Path | -0.03 / -0.03 |  | Path 40 %, Path 40 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 40 %, Path 37 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 37 %, Path 40 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 40 %, Path 45 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 45 %, Path 37 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 37 %, Path 42 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 42 %, Path 46 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 46 %, Path 43 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 43 %, Path 43 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 43 %, Path 45 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 45 %, Path 41 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 41 %, Path 45 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 45 %, Path 44 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 44 %, Path 44 % |
| Environment/Props/Path | -0.03 / -0.03 |  | Path 44 % |
| Environment/Props/Path | -0.03 / -0.03 |  | Tile_6 40 %, Path 36 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 36 %, Path 35 %, Path 53 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 35 %, Path 36 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 36 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 43 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 43 %, Path 42 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 42 %, Path 46 % |
| Environment/Props/Path | -0.04 / 0.00 |  | Path 46 %, Path 38 % |
| Environment/Props/Path | -0.02 / 0.03 |  | Path 38 %, Path 39 % |
| Environment/Props/Path | -0.01 / 0.03 |  | Path 39 %, Path 39 % |
| Environment/Props/Path | -0.03 / 0.01 |  | CrescentPad 76 %, Path 39 % |
| Environment/Props/Path | -0.03 / -0.03 |  | Path 53 % |
| Environment/Props/Path | -0.04 / -0.04 |  |  |
| Environment/Props/Path | -0.04 / -0.04 |  |  |
| Environment/Props/Path | -0.04 / -0.04 |  |  |
| Environment/Props/Path | -0.03 / -0.03 |  | Path 45 % |
| Environment/Props/Path | -0.03 / -0.03 |  | StarPad 80 %, Path 45 % |
| Environment/Props/Path | -0.03 / -0.03 |  | Path 40 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 40 %, Path 47 % |
| Environment/Props/Path | -0.04 / -0.04 |  | VentPlate 64 %, Path 47 %, Path 42 % |
| Environment/Props/Path | -0.04 / -0.04 |  | VentPlate 87 %, Path 42 %, Path 47 % |
| Environment/Props/Path | -0.04 / -0.04 |  | VentPlate 49 %, Path 47 %, Path 46 % |
| Environment/Props/Path | -0.04 / -0.04 |  | ReadPlate_Base 47 %, Path 46 % |
| Environment/Props/Path | -0.04 / -0.04 |  | ReadPlate_Base 55 % |
| Environment/Props/Path | -0.04 / -0.04 |  |  |
| Environment/Props/Path | -0.04 / -0.04 |  |  |
| Environment/Props/Path | -0.03 / -0.03 |  |  |
| Environment/Props/Path | -0.03 / -0.03 |  | Segment_01 61 % |
| Environment/Props/Path | -0.03 / 0.00 |  | Path 57 %, Segment_06 98 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 57 %, Path 58 %, Segment_06 38 % |
| Environment/Props/Path | -0.03 / -0.03 |  | Tile_Star 34 %, Tile_Wave 34 %, Path 58 % |
| Bridges/WindCauseway | - | yes | Path 32 %, Path 30 % |
| Bridges/LightBridge/Segment_01 | - | yes | Path 61 %, Segment_02 46 % |
| Bridges/LightBridge/Segment_02 | - | yes | Segment_01 46 %, Segment_03 46 % |
| Bridges/LightBridge/Segment_03 | - | yes | Segment_02 46 %, Segment_04 46 % |
| Bridges/LightBridge/Segment_04 | - | yes | Segment_03 46 %, Segment_05 46 % |
| Bridges/LightBridge/Segment_05 | - | yes | Segment_04 46 %, Segment_06 46 % |
| Bridges/LightBridge/Segment_06 | - | yes | Path 98 %, Path 38 %, Segment_05 46 % |
| Environment/Ruins/MoonLedge/Segment_0 | - | yes | Segment_1 31 % |
| Environment/Ruins/MoonLedge/Segment_1 | - | yes | Segment_0 31 %, Segment_2 31 % |
| Environment/Ruins/MoonLedge/Segment_2 | - | yes | Segment_1 31 %, Segment_3 31 % |
| Environment/Ruins/MoonLedge/Segment_3 | - | yes | Segment_2 31 %, Segment_4 31 % |
| Environment/Ruins/MoonLedge/Segment_4 | - | yes | Segment_3 31 %, Segment_5 31 % |
| Environment/Ruins/MoonLedge/Segment_5 | - | yes | Segment_4 31 % |
