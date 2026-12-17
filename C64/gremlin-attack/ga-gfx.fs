\ gremlin attack - graphics
\ every shape is drawn as a picture:
\ '.' is an empty pixel and any other
\ character is a set pixel. edit the
\ pictures to change the look. keep
\ each row the same width.

decimal

\ ---- picture readers ----
\ text of a row to a number, msb first
: bits ( addr len -- u ) 0 -rot
  over + swap ?do
  2* i c@ '.' <> 1 and or loop ;

\ 8 rows, up to 16 pixels wide,
\ stored left-justified in 16 bits
: pic: ( "name" -- ) create
  8 0 do refill drop parse-name
  dup >r bits 16 r> - lshift ,
  loop ;

\ sprite rows are 24 pixels wide
: srow ( addr -- addr+3 )
  parse-name drop 3 0 do
  2dup 8 bits swap c! 8 +
  swap 1+ swap loop drop ;
: sprite: ( rows "name" -- )
  create here dup 64 erase 64 allot
  swap 0 ?do refill drop srow loop
  drop ;

\ shield: 32 x 16 pixels (4x2 chars)
: shield: ( "name" -- ) create
  16 0 do refill drop parse-name
  drop 4 0 do dup 8 bits c, 8 +
  loop drop loop ;

\ ---- gremlins (12 x 8, 2 frames) ----
\ top row: the horned gremlin
pic: ga1
##........##
.##.####.##.
..########..
..#..##..#..
..########..
...#.##.#...
....####....
...#....#...
pic: ga2
............
##..####..##
.##########.
..#..##..#..
..########..
...##..##...
....####....
....#..#....

\ middle rows: the tufted gremlin
pic: gb1
.....##.....
....####....
#..######..#
#.##.##.##.#
.##########.
...######...
..##.##.##..
..#......#..
pic: gb2
.....##.....
....####....
...######...
..##.##.##..
.##########.
#..######..#
#..#....#..#
...##..##...

\ bottom rows: the grinning gremlin
pic: gc1
..#......#..
.###....###.
.##########.
.#..####..#.
.##########.
.#.#.##.#.#.
..########..
.#..#..#..#.
pic: gc2
..#......#..
.###....###.
.##########.
.#..####..#.
.##########.
.##.#..#.##.
..########..
#..#....#..#

\ puff of smoke when a gremlin is hit
pic: poof
..#....#....#...
#...#.....#...#.
..#...#.#...#...
.#..#.....#..#..
...#..#.#..#....
#..#........#..#
..#..#.#..#.....
.#.......#...#..

\ ---- sprites ----
8 sprite: player
...........##...........
..........####..........
..........#..#..........
.....##############.....
....################....
...##################...
...##..##..##..##..##...
....################....

7 sprite: shot
##......................
##......................
##......................
##......................
##......................
##......................
##......................

7 sprite: spita
.#......................
#.......................
.#......................
..#.....................
.#......................
#.......................
.#......................

7 sprite: spitb
.#......................
..#.....................
.#......................
#.......................
.#......................
..#.....................
.#......................

\ the bat-winged gremlin bonus target
7 sprite: bonus
#..............#........
##....####....##........
###..######..###........
.######..######.........
..############..........
...#.######.#...........
....#.#..#.#............

8 sprite: boom
.....#.....#....#.......
..#....#.#....#.........
....#..#####...#..#.....
.#...#########....#.....
...###########.#........
.#..#.#####.#..##.......
...##.#.#.#..#.#........
#..#..#.##.#..#..#......

\ ---- shield ----
shield: shieldpic
.....######################.....
...##########################...
..############################..
.##############################.
################################
################################
################################
################################
################################
################################
################################
##########............##########
#########..............#########
########................########
########................########
########................########

\ ---- character codes ----
\ 0-63    rom letters, digits, symbols
\ 64-87   gremlins: 64 + type*8 +
\         frame*4 + shift*2 + half
\ 88-89   poof
\ 90      floor line
\ 96-127  shields: 96 + shield*8 +
\         row*4 + column
88 constant poofc
90 constant floorc
96 constant shieldc

create gpics ga1 , ga2 , gb1 , gb2 ,
  gc1 , gc2 ,

: gchar ( type frame shift half -- c )
  swap 2* + swap 4 * + swap 8 * +
  64 + ;

variable gt  variable gf  variable gp
\ one char row: shift 1 moves the
\ gremlin 4 pixels right
: gbyte ( shift half row -- b )
  2* gp @ + @ rot 4 * rshift
  swap if $ff and else 8 rshift then ;
: gen1 ( type frame -- ) gf ! gt !
  gt @ 2* gf @ + 2* gpics + @ gp !
  4 0 do 8 0 do
  j 2/ j 1 and i gbyte
  gt @ gf @ j 2/ j 1 and gchar
  8 * cset + i + c!
  loop loop ;
: gen-grems 3 0 do 2 0 do
  j i gen1 loop loop ;

\ a 16-pixel picture to two chars
: gen-pic16 ( pic code -- )
  8 * cset + swap 8 0 do
  2dup i 2* + @ dup 8 rshift
  2 pick i + c!
  $ff and swap i + 8 + c! loop 2drop ;

\ ---- shields ----
\ shbuf is the readable copy of the
\ 32 shield chars (the real ones sit
\ under the kernal rom).
create shbuf 256 allot
: shsrc ( idx -- addr ) dup 7 and
  swap 3 rshift 7 and dup 3 and
  swap 2/ 2/ 8 * rot + 4 * +
  shieldpic + ;
: shield-reset 256 0 do
  i shsrc c@ dup i shbuf + c!
  cset shieldc 8 * + i + c! loop ;
: draw-shields 4 0 do 8 0 do
  j 8 * i + shieldc +
  j 9 * 5 + i 3 and + i 2/ 2/ 19 + at
  tuck c! >col 5 swap c!
  loop loop ;

\ ---- sprites to vic memory ----
create sprtab player , shot ,
  spita , spitb , bonus , boom ,
0 constant s-player
1 constant s-shot
2 constant s-spita
3 constant s-spitb
4 constant s-bonus
5 constant s-boom
: load-sprites 6 0 do
  i 2* sprtab + @ sprs i 64 * +
  64 move loop ;

: gfx-init copyrom gen-grems
  poof poofc gen-pic16
  cset floorc 8 * + 8 0 fill
  $ff cset floorc 8 * + c!
  shield-reset load-sprites ;
