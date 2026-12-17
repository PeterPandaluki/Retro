# Gremlin Attack (Commodore 64, durexForth)

An original fixed shooter for the C64, written in
[durexForth](https://github.com/jkotlinski/durexforth) 5. A formation of
40 gremlins marches back and forth down the screen. Shoot them before they
land, hide behind the shields, and hit the bat-winged gremlin that flies
across the top for mystery points.

![Title screen](screenshots/title.png) ![In play](screenshots/play.png)

## Playing it in VICE

You need the [VICE](https://vice-emu.sourceforge.io/) emulator (`x64sc`) and
durexForth 5 from its
[releases page](https://github.com/jkotlinski/durexforth/releases): the
`.crt` cartridge is the easiest way in.

1. Start VICE with the durexForth cartridge
   (File > Attach cartridge image > CRT, then reset), or from a terminal:
   `x64sc -cartcrt durexforth-v5_0_0.crt`
2. Attach `gremlin-attack.d64` as drive 8 (File > Attach disk image > Drive 8).
3. At the durexForth prompt type:

   ```
   include gremlin
   ```

   Loading takes a little while. The title screen appears when it's done.

If you'd rather use the durexForth disk than the cartridge: boot it, then
swap drive 8 to `gremlin-attack.d64` before typing `include gremlin`.

After you quit, type `run` to play again without reloading.

### Controls

| Action | Joystick (port 2) | Keyboard |
| --- | --- | --- |
| Move | left / right | Z / X |
| Fire | fire | Space or left Shift |
| Quit to Forth | | Q |

In VICE, map a joystick or the keypad to port 2 under
Preferences > Settings > Input devices > Joystick. Without one the keyboard
works fine.

## Files

| File | What's in it |
| --- | --- |
| `gremlin.fs` | Loader: includes the other three files and starts the game |
| `ga-hw.fs` | Hardware: memory map, VIC-II bank switch, sprites, SID, input, random numbers |
| `ga-gfx.fs` | All the graphics, drawn as `.`/`#` pictures you can edit, plus the code that turns them into characters and sprites |
| `ga-game.fs` | Game logic: formation, shots, shields, bonus, scoring, title screen |
| `build.sh` | Rebuilds `gremlin-attack.d64` from the `.fs` files |
| `gremlin-attack.d64` | Ready-built disk with the four files on it |

On the C64 the files are named without `.fs` (`gremlin`, `ga-hw`, ...).
The source is written in lower case on purpose: durexForth words are lower
case, and `petcat` turns upper-case ASCII into shifted PETSCII.

### Rebuilding the disk

`build.sh` needs `petcat` and `c1541`, which come with VICE:

```
./build.sh
```

You can also edit the files on the C64 itself with durexForth's `v` editor.

## How it works

The game follows the formation-shooter algorithm from the project chat:

- **Formation.** Gremlins are custom characters, not sprites, because the
  C64 only has 8 sprites. Each gremlin is 12 pixels wide and drawn into two
  characters, with a second, pre-shifted copy so the formation can move in
  4-pixel steps. Exactly one gremlin moves per frame, bottom row first, so the
  formation speeds up by itself as gremlins die. When every live gremlin has
  moved, the formation either steps sideways or, at an edge, drops one row and
  turns round. Live-per-column counts give the left and right edges without
  scanning the grid.
- **Shots and collisions.** The player's shot, three gremlin spits and the bonus
  bat are hardware sprites. Collisions are checked by reading the screen
  character under the tip of each shot, through a 256-byte table that says
  whether a character is empty, a gremlin or a shield.
- **Shields.** Each shield is 8 unique characters, so damage is pixel by pixel:
  a hit clears a small notch in the character's bitmap from the side the shot
  came from. A shot passes through columns that are already gone.
- **Speed.** Forth on a 1 MHz 6502 has about 300 Forth words' worth of time per
  frame, so the code avoids multiply and divide in the main loop (it uses
  lookup tables instead), turns off the Kernal's keyboard interrupt while
  playing, and splits jobs between odd and even frames. It runs at roughly 40
  to 50 frames a second on PAL.

### Memory

durexForth keeps its screen at `$0400` and code from `$0801` up, so the game
moves the VIC-II to bank 3 while it runs and puts everything there:

| Address | Use |
| --- | --- |
| `$cc00` | Game screen |
| `$e000` | Character set (ROM letters and digits are copied into 0-63) |
| `$e800` | Sprite shapes |

`$e000` and up is RAM under the Kernal ROM. The CPU can write to it and the
VIC-II reads it, but the CPU reads the ROM there, so the game keeps a copy of
the shield characters in normal memory for reading back. The game puts the
VIC-II, the colours and the interrupt back as they were when you quit.
