\ gremlin attack - game logic
\ a formation of 40 gremlins marches
\ down the screen. one gremlin moves
\ per frame, so the fewer are left,
\ the faster they go.

decimal

\ ---- layout and tuning ----
24 constant xoff     \ sprite x of px 0
50 constant yoff     \ sprite y of px 0
234 constant py      \ player sprite y
28 constant pxmin
316 constant pxmax
22 constant landrow  \ gremlins here win
77 constant xmax     \ right edge, in
                     \ half-chars (4px)
66 constant by       \ bonus sprite y

variable score   variable hiscore
variable lives   variable level
variable gover   variable hud?
variable autoplay
0 hiscore !  false autoplay !
0 score !  3 lives !  1 level !

\ ---- sound ----
variable sweep
: shoot-snd 40 $20 $08 0 note
  40 sweep ! ;
: pop-snd $18 $80 $08 1 note ;
: boom-snd $05 $80 $0b 1 note ;
: bonus-snd $30 $40 $0a 1 note ;
: thump ( frame -- ) if 7 else 9 then
  $10 $06 2 note ;
: snd-tick sweep @ if -4 sweep +!
  sweep @ 1 sid! then ;

\ ---- score line ----
: hud-labels
  s" score" 0 0 text s" hi" 13 0 text
  s" lives" 23 0 text
  s" wave" 32 0 text
  0 0 40 7 tint ;
: hud-hi hiscore @ 16 0 at .num5 ;
: hud score @ 6 0 at .num5
  lives @ '0' + 29 0 at c!
  level @ 10 digit 37 0 at c!
  '0' + 38 0 at c!  false hud? ! ;
: score+ ( n -- ) score +! true hud? ! ;
: draw-floor 0 24 at 40 floorc fill
  0 24 40 5 tint ;

\ ---- the formation ----
\ gremlin k: 0-7 is the bottom row,
\ 32-39 the top row. x is kept in
\ half-chars so a step is 4 pixels.
create alive 40 allot
create ex 40 allot   \ drawn x (half)
create ey 40 allot   \ drawn row
create eaddr 80 allot \ drawn address
create tcols 10 c, 13 c, 14 c,
variable alive#  variable cur
variable ox  variable oy  variable fdir
variable gframe \ 0 or 4
variable landed
create colcnt 8 allot \ live per column

\ multiply and divide are slow on the
\ 6502, so work out each gremlin's
\ details once, into tables.
create ecol6 40 allot \ x in formation
create erow2 40 allot \ row in formation
create ebase 40 allot \ first char
create ecolr 40 allot \ colour
create epts 40 allot  \ points
: ecol ( k -- col ) 7 and ;
: mk-etab 40 0 do
  i ecol 6 * i ecol6 + c!
  4 i 8 / - dup 2* i erow2 + c!
  1+ 2/ dup 8 * 64 + i ebase + c!
  dup tcols + c@ i ecolr + c!
  3 swap - 10 * i epts + c! loop ;
mk-etab

: ea ( k -- a ) 2* eaddr + ;
: erase-e ( k -- ) ea @
  32 over c! 32 swap 1+ c! ;
: draw-e ( k addr -- ) 2dup swap ea !
  over ebase + c@ gframe @ +
  2 pick ex + c@ 1 and 2* +
  2dup swap c! 1+ over 1+ c!
  >col swap ecolr + c@
  2dup swap c! swap 1+ c! ;
: newpos ( k -- x row )
  dup ecol6 + c@ ox @ +
  swap erow2 + c@ oy @ + ;
: place ( k -- ) dup newpos
  dup landrow < 0= if true landed ! then
  2dup swap 2/ swap at >r
  2 pick ey + c! over ex + c!
  r> draw-e ;
: move-one ( k -- ) dup erase-e place ;

\ leftmost and rightmost live columns
: ebounds ( -- lc rc )
  0 begin dup colcnt + c@ 0= while
  1+ repeat
  7 begin dup colcnt + c@ 0= while
  1- repeat ;
\ after every gremlin has moved, pick
\ the next step: sideways, or down
\ and turn round at an edge.
: cycle-end gframe @ 4 xor gframe !
  gframe @ thump
  ebounds 6 * ox @ + fdir @ + xmax >
  swap 6 * ox @ + fdir @ + 0< or if
  fdir @ negate fdir ! 1 oy +!
  else fdir @ ox +! then ;
: march alive# @ 0= if exit then
  begin cur @ 40 = if
  cycle-end 0 cur ! then
  cur @ alive + c@ 0= while
  1 cur +! repeat
  cur @ move-one 1 cur +! ;

: wave-init 40 0 do 1 i alive + c!
  loop 40 alive# !  colcnt 8 5 fill
  0 cur !  1 fdir !
  0 gframe !  false landed !  16 ox !
  level @ 1- 5 min 3 + oy !
  40 0 do i place loop ;

\ ---- puff of smoke ----
variable poofa  variable pooft
: poof-clear pooft @ if poofa @
  dup c@ poofc = if 32 over c! then
  1+ dup c@ poofc 1+ = if 32 swap c!
  else drop then 0 pooft ! then ;
: poof-tick pooft @ 1 = if
  poof-clear exit then
  pooft @ if -1 pooft +! then ;

: kill ( k -- ) poof-clear
  dup ea @ dup poofa !
  poofc over c! poofc 1+ over 1+ c!
  >col 1 over c! 1 swap 1+ c!
  12 pooft !  dup epts + c@ score+
  dup ecol colcnt + dup c@ 1- swap c!
  0 swap alive + c! -1 alive# +!
  pop-snd ;

\ the gremlin drawn at a char cell
: find-enemy ( cx cy -- k | -1 ) -1
  40 0 do i alive + c@ if
  i ey + c@ 2 pick = if
  i ex + c@ 2/ 3 pick swap - 2 u< if
  drop i leave then then then loop
  nip nip ;

\ ---- shield damage ----
\ hm: pixel column mask, hb: index of
\ the char in shbuf
variable hm  variable hb
: lowest ( -- row | -1 ) -1 8 0 do
  hb @ 7 i - + shbuf + c@ hm @ and if
  drop 7 i - leave then loop ;
: highest ( -- row | -1 ) -1 8 0 do
  hb @ i + shbuf + c@ hm @ and if
  drop i leave then loop ;
: wide ( m -- m ) dup 2* over 2/
  or or $ff and ;
: clr-bits ( idx m -- ) invert
  over shbuf + c@ and
  2dup swap shbuf + c!
  swap cset shieldc 8 * + + c! ;
: chew ( r0 r1 -- ) 1+ 8 min
  swap 0 max ?do
  hb @ i + hm @ wide clr-bits loop ;
\ a shot at pixel column x hits shield
\ char c. up? is true for the
\ player's shot. true if it hit.
: erode ( c x up? -- hit? ) >r
  7 and $80 swap rshift hm !
  shieldc - 8 * hb !
  r> if lowest dup 0< if drop false
  exit then dup 2 - swap
  else highest dup 0< if drop false
  exit then dup 2 + then
  chew true ;

\ what each screen code is:
\ 0 empty, 1 gremlin, 2 shield
create ctype 256 allot  ctype 256 erase
ctype 64 + 24 1 fill
ctype shieldc + 32 2 fill

\ ---- player's shot ----
variable shx  variable shy
variable shon  variable shcx
: shot-off false shon ! 1 spoff ;

\ ---- bonus bat gremlin ----
variable bon  variable bx
variable bdir variable btimer
create bontab 50 , 100 , 150 , 300 ,
: bonus-off false bon ! 5 spoff
  600 rand 600 + btimer ! ;
: bonus-start rnd 1 and if
  0 bx ! 1 bdir ! else
  344 bx ! -1 bdir ! then
  true bon ! 5 spon ;
: move-bonus bon @ if
  bdir @ bx +! bx @ by 5 spxy!
  bx @ 0< bx @ 344 > or if
  bonus-off then exit then
  btimer @ if -1 btimer +! exit then
  alive# @ 6 > if bonus-start
  else bonus-off then ;
: bonus-hit? ( x y -- f )
  bon @ 0= if 2drop false exit then
  16 24 within swap
  bx @ xoff - - 16 u< and ;
: hit-bonus bonus-off
  4 rand 2* bontab + @ score+
  bonus-snd ;

\ ---- player ----
variable px  variable dying
: respawn s-player 0 spshape!
  0 spon  172 px !
  px @ py 0 spxy! ;

\ ---- gremlin spit ----
create spon? 3 allot
create scx 3 allot  \ char column
create stx 6 allot  \ pixel x of tip
create spy 6 allot  \ sprite y
variable firecd  variable spanim
variable sspeed
: spa ( i -- a ) spon? + ;
: stxa ( i -- a ) 2* stx + ;
: sya ( i -- a ) 2* spy + ;
: spit-off ( i -- ) 0 over spa c!
  2 + spoff ;
: spits-off 3 0 do i spit-off loop ;

: player-die dying @ if exit then
  90 dying !  s-boom 0 spshape!
  boom-snd spits-off shot-off ;
: dying-tick -1 dying +!
  dying @ 4 and if 0 spoff
  else 0 spon then
  dying @ if exit then
  -1 lives +! true hud? !
  lives @ 0= if true gover !
  else respawn then ;

: free-spit ( -- i | -1 ) -1
  3 0 do i spa c@ 0= if
  drop i leave then loop ;
\ lowest live gremlin in a column
: col-shooter ( c -- k | -1 ) -1 swap
  40 swap ?do i alive + c@ if
  drop i leave then 8 +loop ;
: shooter ( -- k | -1 ) -1 8 rand
  8 0 do dup i + 7 and col-shooter
  dup 0< 0= if rot drop swap leave
  then drop loop drop ;
: fire-delay ( -- n )
  40 level @ 4 * - 10 max 20 rand + ;
: enemy-fire firecd @ if
  -1 firecd +! exit then
  fire-delay firecd !
  free-spit dup 0< if drop exit then
  shooter dup 0< if 2drop exit then
  over >r  dup ex + c@ 4 * 6 +
  dup r@ stxa !  dup 3 rshift r@ scx + c!
  xoff + 1- r@ 2 + spx!
  ey + c@ 1+ 8 * yoff + dup r@ sya !
  r@ 2 + spy!  1 r@ spa c!
  r> 2 + spon drop ;

: player-hit? ( x y -- f )
  dying @ if 2drop false exit then
  184 192 within swap
  px @ xoff - - 3 - 18 u< and ;
: move-spit ( i -- )
  dup spa c@ 0= if drop exit then
  sspeed @ over sya +!
  dup sya @ over 2 + spy!
  dup sya @ yoff - 6 +
  dup 191 > if drop spit-off exit then
  dup 183 > if over stxa @ over
  player-hit? if drop spit-off
  player-die exit then then
  3 rshift over scx + c@ swap at c@
  dup ctype + c@ 2 = if
  over stxa @ false erode if spit-off
  else drop then exit then
  2drop ;
: spit-anim spanim @ 1+ dup spanim !
  3 and if exit then spanim @
  4 and if s-spitb else s-spita then
  3 0 do dup i 2 + spshape! loop
  drop ;

\ ---- controls ----
variable target
: auto ( -- bits ) rnd $1f and 0= if
  280 rand 30 + target ! then
  px @ target @ - dup abs 3 < if
  drop 0 else 0< if 8 else 4 then
  then 16 or ;
: input ( -- bits ) autoplay @ if
  auto else joy keys or then ;

: fire shon @ if exit then
  px @ 11 + dup shx !
  xoff - 3 rshift shcx !  py 6 - shy !
  true shon !  shx @ shy @ 1 spxy!
  1 spon shoot-snd ;
: move-player ( bits -- )
  ?dup 0= if exit then px @ >r
  dup 4 and if -2 px +! then
  dup 8 and if 2 px +! then
  16 and if fire then
  px @ pxmin max pxmax min px !
  px @ r> <> if px @ 0 spx! then ;

\ the shot's x never changes, so only
\ its row is worked out each frame.
: move-shot shon @ 0= if exit then
  -5 shy +!  shy @ dup 1 spy!
  yoff - dup 8 < if drop shot-off exit
  then
  dup 24 < if shx @ xoff - over
  bonus-hit? if drop hit-bonus shot-off
  exit then then
  3 rshift shcx @ swap at c@
  dup ctype + c@ ?dup 0= if drop exit
  then
  1 = if drop shcx @ shy @ yoff -
  3 rshift find-enemy dup 0< if drop
  else kill shot-off then exit then
  shx @ xoff - true erode if shot-off
  then ;

\ ---- one frame ----
\ a pal frame is 20 ms, which is not
\ much for forth on a 1 mhz 6502, so
\ some jobs run on odd frames only and
\ others on even frames.
variable fcount
: odd-frame 3 0 do i move-spit loop
  spit-anim ;
: even-frame dying @ 0= if enemy-fire
  landed @ if false landed !
  1 lives ! player-die then then
  move-bonus poof-tick snd-tick
  quitkey? if true gover ! then ;
: tick vsync  1 fcount +!
  hud? @ if hud then
  dying @ if dying-tick else
  input move-player march then
  move-shot
  fcount @ 1 and if odd-frame
  else even-frame then ;

\ ---- game flow ----
: sprites-init 0 $d015 c!
  s-player 0 spshape! s-shot 1 spshape!
  3 0 do s-spita i 2 + spshape! loop
  s-bonus 5 spshape!
  1 0 spcol! 7 1 spcol!
  3 0 do 8 i 2 + spcol! loop
  4 5 spcol! ;
: wave-start cls hud-labels draw-floor
  shield-reset draw-shields
  sprites-init wave-init respawn
  spits-off shot-off bonus-off
  0 pooft !  0 dying !  60 firecd !
  \ spit moves every other frame
  level @ 3 > if 6 else 4 then sspeed !
  hud-hi
  true hud? ! ;
: wave begin tick
  gover @ alive# @ 0= or until ;
: game-over score @ hiscore @ max
  hiscore !  0 $d015 c!  hud hud-hi
  s" game over" 15 12 text
  15 12 9 2 tint
  150 0 do vsync loop ;
: game 0 score ! 3 lives ! 1 level !
  false gover ! begin wave-start wave
  gover @ 0= while 1 level +! repeat
  game-over ;

\ ---- title screen ----
: show-grem ( type y -- )
  over tcols + c@ >r >r
  0 0 0 gchar dup 13 r@ at c!
  1+ 14 r@ at c!  13 r> 2 r> tint ;
: title ( -- play? ) cls sprites-init
  hud-labels hud hud-hi
  s" gremlin attack" 13 4 text
  13 4 14 13 tint
  0 9 show-grem  s" = 30 points" 16 9 text
  1 11 show-grem s" = 20 points" 16 11 text
  2 13 show-grem s" = 10 points" 16 13 text
  128 178 5 spxy! 5 spon
  s" = mystery" 16 16 text
  s" press fire to play" 11 20 text
  11 20 18 3 tint
  s" q to quit" 15 22 text
  s" joystick 2, or z x and space"
  6 24 text 6 24 28 12 tint
  autoplay @ if true exit then
  begin vsync input 16 and 0= until
  begin vsync quitkey? if 5 spoff
  false exit then input 16 and until
  5 spoff true ;

: run mkrows gfx-init vic-game
  sid-init begin title while game
  repeat vic-forth page ;
