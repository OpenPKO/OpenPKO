# Tales of Pirates Godot port

The Godot client and the content converter of the D3D9 game Tales of Pirates.

## Characters

**Character kind**:
The type of a character body: Player, Creature, Boat or Tower. It selects how the client loads the body.
_Avoid_: modal type

**Body**:
The part of a character entry that tells how the client builds the character: its kind, its rig and the fields of
that kind only.

**Player (kind)**:
A body made from the skeleton of a player rig and item meshes. NPCs and monsters can have it too. It is not the
player control type.

**Creature (kind)**:
A body that is one model file with its own skeleton. Monsters, NPCs, trees, ores and wrecks use it.

**Rig**:
The data that tells how a body moves: an optional skeleton file, a list of clips, and the actions that play the
clips. Its id is the legacy action set id, so each id is unique for all kinds.
_Avoid_: action set (only the legacy name of the rig id)

**Clip**:
One animation of a rig. It comes from the glb that drives the body or from a different glb file, and can name an
animation in that file that has a different name.
