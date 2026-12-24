# Tales of Pirates Godot port

The project aims to port D3D9 C++ game Tales of Pirates to Godot.

## Reference repo

The original game reference code is at https://github.com/mothannakhzaleh/TalesOfPirateDX9: C++ sources in `sources/`,
server binaries and Lua scripts in `server/`, database schema in `mssql/`. All reference paths in the docs are relative
to the root of that repo. If your instructions name a local copy, read the code there. If not, read it from GitHub.
Do not change the reference code.

## Read before you act

| When                                                                                 | Read                             |
| ------------------------------------------------------------------------------------ | -------------------------------- |
| Writing, naming or reviewing any C#, or designing types or tests in a spec or ticket | `docs/agents/standards.md`       |
| Adding or changing a legacy packet, its decoder or its encoder                       | `docs/agents/legacy-protocol.md` |
| Checking client behaviour in the engine, the editor or live                          | `docs/agents/testing.md`         |
| Adding world hover, click interactions, NPC actions or UI drag                       | `docs/agents/cursors.md`         |
| Adding or renaming a UI component, style variation or theme key                      | `docs/agents/ui-standards.md`    |
| Changing the converter or the converted content                                      | `docs/agents/content.md`         |
