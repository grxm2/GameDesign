# Stage 2 puzzle model audit

| Model | Ground gap (min / max, m) | Over void | Overlaps |
|---|---|---|---|
| Puzzle/CounterweightLift/Frame | - | yes | PlatformLeft 89 %, PlatformRight 89 %, RopesLeft_Hang 100 %, RopesRight_Hang 100 %, Sandstone boarding ramp 32 %, Brass dock threshold 45 %, Sandstone post footing 77 %, Brass footing collar 97 %, Sandstone post footing 77 %, Brass footing collar 97 %, Recessed pulley housing 88 %, Brass sheave 96 %, Pulley axle cap 100 %, Recessed pulley housing 88 %, Brass sheave 96 %, Pulley axle cap 100 %, PlatformLeft boarding hinge 58 %, PlatformRight boarding hinge 58 %, Path 47 %, Path 87 %, Path 38 % |
| Puzzle/CounterweightLift/PlatformLeft | **0.45 / 0.45 FLOATING** | 1/5 | Frame 89 % |
| Puzzle/CounterweightLift/PlatformRight | **0.45 / 0.45 FLOATING** | 1/5 | Frame 89 % |
| Puzzle/CounterweightLift/RopesLeft_Hang | 0.00 / 0.85 |  | Frame 100 %, Recessed pulley housing 50 %, Brass sheave 50 %, Pulley axle cap 50 % |
| Puzzle/CounterweightLift/RopesRight_Hang | 0.00 / 0.85 |  | Frame 100 %, Recessed pulley housing 50 %, Brass sheave 50 %, Pulley axle cap 50 % |
| Puzzle/CounterweightLift/Sandstone boarding ramp | -0.23 / -0.23 |  | Frame 32 %, Path 36 %, Path 82 %, Path 100 %, Path 100 %, Path 100 % |
| Puzzle/CounterweightLift/Brass dock threshold | 0.00 / 0.24 |  | Frame 45 %, PlatformLeft boarding hinge 33 %, PlatformRight boarding hinge 33 % |
| Puzzle/CounterweightLift/Sandstone post footing | -0.15 / -0.12 |  | Frame 77 %, Brass footing collar 50 % |
| Puzzle/CounterweightLift/Brass footing collar | **0.14 / 0.15 FLOATING** |  | Frame 97 %, Sandstone post footing 50 % |
| Puzzle/CounterweightLift/Sandstone post footing | -0.15 / -0.15 |  | Frame 77 %, Brass footing collar 50 % |
| Puzzle/CounterweightLift/Brass footing collar | **0.13 / 0.13 FLOATING** |  | Frame 97 %, Sandstone post footing 50 % |
| Puzzle/CounterweightLift/Recessed pulley housing | - | yes | Frame 88 %, RopesLeft_Hang 50 %, Brass sheave 99 %, Pulley axle cap 100 % |
| Puzzle/CounterweightLift/Brass sheave | - | yes | Frame 96 %, RopesLeft_Hang 50 %, Recessed pulley housing 99 %, Pulley axle cap 100 % |
| Puzzle/CounterweightLift/Pulley axle cap | - | yes | Frame 100 %, RopesLeft_Hang 50 %, Recessed pulley housing 100 %, Brass sheave 100 % |
| Puzzle/CounterweightLift/Recessed pulley housing | - | yes | Frame 88 %, RopesRight_Hang 50 %, Brass sheave 99 %, Pulley axle cap 100 % |
| Puzzle/CounterweightLift/Brass sheave | - | yes | Frame 96 %, RopesRight_Hang 50 %, Recessed pulley housing 99 %, Pulley axle cap 100 % |
| Puzzle/CounterweightLift/Pulley axle cap | - | yes | Frame 100 %, RopesRight_Hang 50 %, Recessed pulley housing 100 %, Brass sheave 100 % |
| Puzzle/CounterweightLift/PlatformLeft boarding hinge | -0.04 / 0.15 |  | Frame 58 %, Brass dock threshold 33 % |
| Puzzle/CounterweightLift/PlatformRight boarding hinge | -0.04 / 0.15 |  | Frame 58 %, Brass dock threshold 33 % |
| Puzzle/Switch_Sunstone stair | -0.14 / -0.14 |  | Path 55 % |
| Puzzle/SkyGlass/Tile_01 | 0.00 / 0.00 | 4/5 | Tile_02 43 %, Path 41 % |
| Puzzle/SkyGlass/Tile_02 | - | yes | Tile_01 43 %, Tile_03 43 % |
| Puzzle/SkyGlass/Tile_03 | - | yes | Tile_02 43 %, Tile_04 43 % |
| Puzzle/SkyGlass/Tile_04 | - | yes | Tile_03 43 %, Tile_05 43 % |
| Puzzle/SkyGlass/Tile_05 | - | yes | Tile_04 43 %, Tile_06 43 % |
| Puzzle/SkyGlass/Tile_06 | -0.04 / 0.01 | 3/5 | Tile_05 43 %, Path 50 % |
| Puzzle/Switch_SkyGlass | -0.15 / -0.15 |  | Lens vault sandstone footing 53 % |
| Puzzle/Barrier | -0.24 / -0.01 |  | Path 59 %, Path 31 % |
| Puzzle/Plate/Model | -0.19 / -0.19 |  | WeightTablet 31 %, Path 43 %, Path 100 % |
| Puzzle/Plate/WeightTablet | 0.00 / 0.00 |  | Model 31 %, Beacon 74 % |
| Puzzle/Plate/Beacon | **0.12 / 0.12 FLOATING** |  | WeightTablet 74 % |
| Puzzle/ExitPortal | 0.00 / 0.00 |  | Seed receiver pedestal 79 %, Seed receiver inlay 100 %, Path 35 % |
| Puzzle/Sunrail waygate/Tide release | -0.21 / -0.14 | 1/5 |  |
| Puzzle/Sunrail waygate/CounterweightLift_Platform | **1.52 / 1.56 FLOATING** | 3/5 |  |
| Puzzle/Sunrail waygate/Winch rope 1 | - | yes | Sun seed 37 % |
| Puzzle/Sunrail waygate/Winch rope 2 | - | yes | Sun seed 37 % |
| Puzzle/Sunrail waygate/Sandstone junction | 0.00 / 0.00 |  | Sandstone sunrail 37 %, Sandstone sunrail 34 % |
| Puzzle/Sunrail waygate/Sandstone sunrail | **0.38 / 0.42 FLOATING** |  |  |
| Puzzle/Sunrail waygate/Sandstone sunrail | **0.28 / 0.31 FLOATING** |  |  |
| Puzzle/Sunrail waygate/Sandstone sunrail | **0.22 / 0.23 FLOATING** |  |  |
| Puzzle/Sunrail waygate/Sandstone sunrail | **0.19 / 0.19 FLOATING** |  | Sandstone junction 37 % |
| Puzzle/Sunrail waygate/Sandstone sunrail | **0.06 / 0.06 FLOATING** |  | Sandstone junction 34 % |
| Puzzle/Sunrail waygate/Seed receiver pedestal | -0.05 / -0.05 |  | ExitPortal 79 %, Seed receiver inlay 43 %, Path 61 % |
| Puzzle/Sunrail waygate/Seed receiver inlay | **0.14 / 0.14 FLOATING** |  | ExitPortal 100 %, Seed receiver pedestal 43 % |
| Puzzle/Sunrail waygate/Sun seed | - | yes | Winch rope 1 37 %, Winch rope 2 37 % |
| Environment/Props/LensPedestal/Brass_Ring | **1.06 / 1.11 FLOATING** |  | Lens_Glass 100 % |
| Environment/Props/LensPedestal/Lens_Glass | **1.21 / 1.25 FLOATING** |  | Brass_Ring 100 % |
| Environment/Props/LensPedestal/Pedestal | -0.14 / -0.05 |  |  |
| Environment/Props/Lens beam | **0.12 / 0.16 FLOATING** |  | Plinth_And_Coping 38 %, Running_Bond 35 % |
| Environment/Props/Path | -0.04 / -0.04 |  |  |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 32 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 32 %, Path 39 %, Path 59 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 39 %, Path 46 %, Path 45 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 46 %, Path 44 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Sandstone boarding ramp 36 %, Path 44 %, Path 43 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Sandstone boarding ramp 82 %, Path 43 %, Path 49 % |
| Environment/Props/Path | -0.18 / -0.05 |  | Sandstone boarding ramp 100 %, Path 49 %, Path 51 % |
| Environment/Props/Path | -0.21 / -0.04 |  | Frame 47 %, Sandstone boarding ramp 100 %, Path 51 %, Path 36 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Frame 87 %, Sandstone boarding ramp 100 %, Path 36 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 59 %, Path 45 %, Path 51 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 51 %, Path 46 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 46 %, Path 46 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 46 %, Path 50 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 50 %, Path 36 % |
| Environment/Props/Path | -0.06 / -0.05 |  | Path 36 %, Path 41 % |
| Environment/Props/Path | -0.06 / -0.05 |  | Path 41 %, Path 45 % |
| Environment/Props/Path | -0.08 / -0.05 |  | Path 45 %, Path 48 % |
| Environment/Props/Path | -0.07 / -0.04 |  | Path 48 %, Path 42 % |
| Environment/Props/Path | -0.05 / -0.03 |  | Path 42 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Frame 38 %, Path 34 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 34 %, Path 51 %, Path 55 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 51 %, Path 45 %, Path 100 %, Path 36 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Switch_Sunstone stair 55 %, Path 45 %, Path 31 %, Path 34 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 31 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 55 % |
| Environment/Props/Path | -0.05 / -0.05 |  |  |
| Environment/Props/Path | -0.05 / -0.05 |  |  |
| Environment/Props/Path | -0.05 / -0.05 |  |  |
| Environment/Props/Path | -0.05 / -0.05 |  |  |
| Environment/Props/Path | -0.05 / -0.05 |  |  |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 31 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 31 % |
| Environment/Props/Path | -0.05 / -0.05 |  |  |
| Environment/Props/Path | -0.05 / -0.05 |  |  |
| Environment/Props/Path | -0.05 / -0.04 |  | Path 44 % |
| Environment/Props/Path | -0.07 / -0.05 |  | Path 44 %, Path 39 %, Lens vault sandstone footing 36 % |
| Environment/Props/Path | -0.08 / -0.07 |  | Path 39 %, Path 30 %, Lens vault sandstone footing 46 % |
| Environment/Props/Path | -0.07 / -0.06 |  | Path 30 %, Lens vault sandstone footing 47 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 43 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 43 %, Path 45 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 45 %, Path 46 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 46 %, Path 48 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 48 %, Path 45 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 45 %, Path 48 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 48 %, Path 46 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 46 %, Path 47 % |
| Environment/Props/Path | -0.05 / 0.00 |  | Path 47 %, Path 47 % |
| Environment/Props/Path | -0.05 / -0.05 | 1/5 | Path 47 %, Path 44 % |
| Environment/Props/Path | -0.05 / -0.05 | 1/5 | Path 44 %, Path 42 % |
| Environment/Props/Path | -0.06 / -0.02 | 1/5 | Tile_01 41 %, Path 42 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Path 100 %, Path 34 %, Path 44 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 36 %, Path 44 %, Path 54 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 54 %, Path 45 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 45 %, Path 46 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 46 %, Path 53 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 53 %, Path 49 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 49 %, Path 47 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 47 %, Path 44 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 44 %, Path 46 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 46 %, Path 47 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 47 %, Path 50 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 50 %, Path 45 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 45 %, Path 53 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 53 %, Path 43 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 43 %, Path 41 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 41 %, Path 45 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 45 %, Path 39 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 39 %, Path 42 % |
| Environment/Props/Path | -0.13 / -0.04 |  | Path 42 %, StoneBridge 93 % |
| Environment/Props/Path | -0.10 / -0.06 |  | Tile_06 50 % |
| Environment/Props/Path | -0.07 / -0.04 |  |  |
| Environment/Props/Path | -0.05 / -0.04 |  | Path 49 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 49 %, Path 47 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 47 %, Path 53 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Model 43 %, Path 53 %, Path 45 % |
| Environment/Props/Path | -0.04 / -0.04 |  | Model 100 %, Path 45 % |
| Environment/Props/Path | -0.07 / -0.04 |  | Barrier 59 %, Path 45 % |
| Environment/Props/Path | -0.06 / -0.03 |  | Barrier 31 %, Path 45 %, Path 46 % |
| Environment/Props/Path | -0.05 / -0.03 |  | Path 46 %, Path 47 % |
| Environment/Props/Path | -0.05 / -0.02 |  | Path 47 %, Path 49 % |
| Environment/Props/Path | -0.05 / -0.04 |  | Path 49 %, Path 43 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 43 %, Path 46 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 46 %, Path 40 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 40 %, Path 37 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 37 %, Path 39 % |
| Environment/Props/Path | -0.05 / -0.05 |  | Path 39 %, Path 50 % |
| Environment/Props/Path | -0.04 / -0.04 |  | ExitPortal 35 %, Seed receiver pedestal 61 %, Path 50 % |
| Bridges/StoneBridge | - | yes | Path 93 % |
| Environment/Ruins/Lens vault sandstone footing | - | yes | Switch_SkyGlass 53 %, Path 36 %, Path 46 %, Path 47 %, Stone_And_Moss 30 %, Stone_And_Moss 30 %, Stone_And_Moss 30 %, Stone_And_Moss 30 %, Stone_And_Moss 30 % |
| Environment/Ruins/Wall/Plinth_And_Coping | -0.16 / -0.06 |  | Running_Bond 100 %, Stone_And_Moss 80 %, Pillar_Intact_Warm 42 % |
| Environment/Ruins/Wall/Running_Bond | **0.11 / 0.21 FLOATING** |  | Plinth_And_Coping 100 %, Pillar_Intact_Warm 32 % |
| Environment/Ruins/Wall/Stone_And_Moss | -0.15 / -0.07 |  | Lens vault sandstone footing 30 %, Plinth_And_Coping 80 % |
| Environment/Ruins/Wall/Plinth_And_Coping | -0.11 / -0.07 |  | Lens beam 38 %, Running_Bond 100 %, Stone_And_Moss 80 % |
| Environment/Ruins/Wall/Running_Bond | **0.16 / 0.20 FLOATING** |  | Lens beam 35 %, Plinth_And_Coping 100 % |
| Environment/Ruins/Wall/Stone_And_Moss | -0.12 / -0.09 |  | Lens vault sandstone footing 30 %, Plinth_And_Coping 80 % |
| Environment/Ruins/Wall/Plinth_And_Coping | -0.07 / -0.07 |  | Running_Bond 100 %, Stone_And_Moss 80 %, Pillar_Intact_Warm 45 % |
| Environment/Ruins/Wall/Running_Bond | **0.20 / 0.21 FLOATING** |  | Plinth_And_Coping 100 %, Pillar_Intact_Warm 35 % |
| Environment/Ruins/Wall/Stone_And_Moss | -0.08 / -0.08 |  | Lens vault sandstone footing 30 %, Plinth_And_Coping 80 % |
| Environment/Ruins/Wall/Plinth_And_Coping | -0.17 / -0.07 |  | Running_Bond 100 %, Stone_And_Moss 80 %, Pillar_Intact_Warm 48 % |
| Environment/Ruins/Wall/Running_Bond | **0.11 / 0.20 FLOATING** |  | Plinth_And_Coping 100 %, Pillar_Intact_Warm 38 % |
| Environment/Ruins/Wall/Stone_And_Moss | -0.18 / -0.08 |  | Lens vault sandstone footing 30 %, Plinth_And_Coping 80 % |
| Environment/Ruins/Wall/Plinth_And_Coping | -0.20 / -0.14 |  | Running_Bond 100 %, Stone_And_Moss 80 %, Pillar_Intact_Warm 56 % |
| Environment/Ruins/Wall/Running_Bond | **0.07 / 0.13 FLOATING** |  | Plinth_And_Coping 100 %, Pillar_Intact_Warm 44 % |
| Environment/Ruins/Wall/Stone_And_Moss | -0.22 / -0.16 |  | Lens vault sandstone footing 30 %, Plinth_And_Coping 80 % |
| Environment/Ruins/IronGrille_2m | -0.07 / 0.00 |  |  |
| Environment/Ruins/IronGrille_Crawl | -0.04 / -0.01 |  |  |
| Environment/Ruins/IronGrille_2m | -0.01 / 0.00 |  |  |
| Environment/Ruins/IronGrille_2m | -0.01 / 0.00 |  |  |
| Environment/Ruins/IronGrille_2m | -0.01 / 0.00 |  | Pillar_Intact_Warm 33 % |
| Environment/Ruins/Pillar_Intact_Warm | -0.02 / 0.06 |  | Plinth_And_Coping 48 %, Running_Bond 38 % |
| Environment/Ruins/Pillar_Intact_Warm | -0.01 / 0.00 |  |  |
| Environment/Ruins/Pillar_Intact_Warm | -0.01 / 0.00 |  | Plinth_And_Coping 45 %, Running_Bond 35 %, IronGrille_2m 33 % |
| Environment/Ruins/Pillar_Intact_Warm | -0.10 / -0.01 |  | Plinth_And_Coping 42 %, Running_Bond 32 %, Plinth_And_Coping 56 %, Running_Bond 44 % |
| Environment/Ruins/Pillar_Intact_Warm | -0.02 / 0.01 |  |  |
| Environment/Ruins/Pillar_Broken_Warm | -0.13 / 0.04 |  |  |
| Environment/Ruins/Pillar_Intact_Warm | 0.00 / 0.00 |  |  |
| Environment/Ruins/Pillar_Intact_Warm | 0.00 / 0.00 |  |  |
| Environment/Ruins/Pillar_Broken_Warm | -0.14 / -0.02 |  |  |
