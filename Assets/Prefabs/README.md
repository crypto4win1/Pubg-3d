# Prefabs note

Character, vehicle and building prefabs are **generated at runtime** by
`Assets/Scripts/BattleRoyale/CharacterAssembler.cs` and the
`Assets/Scripts/Weapons/*Factory.cs` classes. This keeps the project free of
fragile YAML references and guarantees every fighter/vehicle is wired exactly
like the code expects.

`P_Player.prefab` and `P_Bot.prefab` are thin entry prefabs that carry the
`CharacterAssembler` component for Editor inspection; `MatchManager` does not
require them (it calls the assembler directly).
