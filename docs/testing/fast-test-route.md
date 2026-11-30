# Fast Test Route (Nov 30, 2026)

The working copy, with Result dropdowns and comments, is the shared doc:
https://claude.ai/artifact/H6XaYgvZtktj74RgUr9SYE

It replaces `test-cases.md` (kept for reference): the same tests, reorganized for speed.

- **One horse does almost everything.** Ten test presets named *Pack: ...* (Town, Trail, Tough, Slowpoke,
  Standing, Left alone, Scaredy, Runner, Care A, Care B) give any horse a group of coat habits; together they
  cover all 66, each once. F11 cycles presets, F12 steps trust. Which coat has which habit is data, checked by
  the unit tests (`TestModeTests.HabitPacksCoverEverySignatureOnAnyHorse`, `CoatTests`).
- **Set up once:** `TestPersonalities = true`, `ExperienceSpeed = 20`, `LogLevel = Debug`.
- **One game reload** (Session 6) and one INI change at the end, instead of one per stage.

| Session | Where | About | Covers (old test numbers) |
| --- | --- | --- | --- |
| 1 | Valentine, town and stable | 45 min | 13.4-13.6, 16.1-16.7, 16.10, 9.4, 9.5, 13.3, 11.2, 11.4, 11.7-11.10, town and care habits, Showboat |
| 2 | The trail, hills, Dakota River | 45 min | 14.1-14.5, 14.7, 12.9-12.10, 16.4, 16.8-16.9, 11.1, 11.3, 11.5, 11.6, trail, slowpoke, standing, left-alone and racing habits |
| 3 | Wolves and a gunfight | 40 min | 10.2-10.8, 11.11, 14.4, 10.6, scaredy, runner and fighter habits, Curious, Bounty stomper, Prankster |
| 4 | Camp | 15 min | 16.1 (gang), 16.11, 12.82, Camp creeper, Soul stare, Jealous, Short king, Snob |
| 5 | A wild horse | 15 min | 10.9, 13.2 |
| 6 | A mission, one reload, test mode off | 30 min | 10.1, 11.15, 12.22, 14.9, 16.13, 13.1, 14.8, 9.9, 11.16, 16.12 |
| 7 | Coat spot-check (optional, as you meet them) | - | 12.11, 11.12-11.14, 12.21, Bribable, Treat tantrum, 14.6, 12.93 |
| 8 | Release check (last) | - | Stage 15, 10.11 |
