# Start Game → story intro flow test

- [x] main menu is up
- [x] Start Game opens the story (scene: StoryIntro)
- [x] skipping returns to the menu (scene: MainMenu)
- [x] the view-mode screen is open on return
  - canvas: UI ScreenSpaceOverlay order 10 enabled True
  - group ModeSelectPanel: alpha 1.00 active True
  - group fx_Ribbon: alpha 1.00 active True
  - group Title: alpha 1.00 active True
  - group IsometricCard: alpha 1.00 active True
  - group fx_Glow: alpha 0.00 active True
  - group SplitCard: alpha 1.00 active True
  - group fx_Glow: alpha 1.00 active True
  - group Footer: alpha 1.00 active True
  - group Keys: alpha 1.00 active True
  - group BackButton: alpha 1.00 active True
  - card IsometricCard: active True pos (-370.00, -6.00) scale (1.00, 1.00, 1.00)
  - card SplitCard: active True pos (370.00, -6.00) scale (1.00, 1.00, 1.00)
  - parent UI: active True scale (0.50, 0.50, 0.50)
  - story overlays left: 1 canvases; CinematicPlaying False, HoldIntros False
- [ ] second Start Game goes straight to the view-mode screen (story once per launch)

Ran 15.5 s. Errors: 0
