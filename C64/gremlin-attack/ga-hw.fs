\ gremlin attack - hardware layer
\ memory map, vic-ii, sprites, sid,
\ input and random numbers.
\
\ durexforth keeps its own screen at
\ $0400 and code from $0801 upward, so
\ the game moves the vic-ii to bank 3
\ ($c000-$ffff) while it runs:
\   $cc00 screen (40x25)
\   $e000 character set (2k)
\   $e800 sprite shapes (64 bytes each)
\ $e000-$ffff is ram under the kernal
\ rom. the cpu can write there and the
\ vic-ii reads it, but the cpu reads
\ rom, so the game keeps shadow copies
\ of anything it needs to read back.

decimal

\ some durexforth builds lack these
0 constant false  -1 constant true

$cc00 constant scr    \ game screen
$d800 constant colram \ colour ram
$e000 constant cset   \ character set
$e800 constant sprs   \ sprite shapes
$a0 constant sprptr   \ ptr of shape 0
scr $3f8 + constant sptrs

\ ---- screen helpers ----
create rowtab 50 allot
: mkrows 25 0 do
  i 40 * scr + i 2* rowtab + ! loop ;
: at ( x y -- addr ) 2* rowtab + @ + ;
: >col ( scr-addr -- col-addr )
  $0c00 + ;
: cls scr 1000 32 fill
  colram 1000 1 fill ;
\ numbers by repeated subtraction,
\ which is much faster than dividing
create pow10 10000 , 1000 , 100 , 10 , 1 ,
: digit ( u p -- u' char ) '0' -rot
  begin 2dup u< 0= while tuck - swap
  rot 1+ -rot repeat drop swap ;
\ petscii text to screen codes
: >sc ( c -- c ) dup $40 and if
  $3f and then ;
: text ( addr len x y -- ) at
  swap 0 ?do over i + c@ >sc
  over i + c! loop 2drop ;
: tint ( x y len colour -- )
  >r >r at >col r> r> fill ;
: .num5 ( u addr -- ) swap 5 0 do
  i 2* pow10 + @ digit
  2 pick i + c! loop 2drop ;

\ ---- sprites ----
create bitt 1 c, 2 c, 4 c, 8 c,
  16 c, 32 c, 64 c, 128 c,
: spx! ( x n -- )
  2dup 2* $d000 + c!
  bitt + c@ swap $100 and if
  $d010 c@ or else
  invert $d010 c@ and then $d010 c! ;
: spy! ( y n -- ) 2* $d001 + c! ;
: spxy! ( x y n -- ) tuck spy! spx! ;
: spon ( n -- )
  bitt + c@ $d015 c@ or $d015 c! ;
: spoff ( n -- ) bitt + c@
  invert $d015 c@ and $d015 c! ;
: spcol! ( c n -- ) $d027 + c! ;
: spshape! ( shape n -- )
  swap sprptr + swap sptrs + c! ;

\ ---- raster sync ----
\ wait for the raster to leave lines
\ 256+ : the start of a new frame.
: vsync
  begin $d011 c@ $80 and until
  begin $d011 c@ $80 and 0= until ;

\ ---- random numbers (xorshift) ----
variable seed  $1d2b seed !
: rnd ( -- u ) seed @
  dup 7 lshift xor dup 9 rshift xor
  dup 8 lshift xor dup seed ! ;
: rand ( n -- 0..n-1 )
  >r rnd 0 r> um/mod drop ;

\ ---- input ----
\ the game turns off the kernal's
\ timer interrupt to save time, so it
\ reads the keyboard matrix itself.
\ returns bits: 4 left, 8 right, 16 fire
: joy ( -- bits ) $ff $dc00 c!
  $dc00 c@ invert $1c and ;
\ is the key in matrix column/row down?
: kdown ( colmask rowmask -- f )
  swap $dc00 c! $dc01 c@ and 0= ;
\ keyboard: z left, x right,
\ space or left shift fire.
: keys ( -- bits ) 0
  $fd $dc00 c! $dc01 c@
  dup $10 and 0= if swap 4 or swap then
  $80 and 0= if 16 or then
  $fb $dc00 c! $dc01 c@
  $80 and 0= if 8 or then
  $7f $dc00 c! $dc01 c@
  $10 and 0= if 16 or then
  $ff $dc00 c! ;
: quitkey? ( -- f ) $7f $40 kdown
  $ff $dc00 c! ;
: irq-off $7f $dc0d c! $dc0d c@ drop ;
: irq-on $81 $dc0d c! ;

\ ---- sid sound ----
: sid! ( c reg -- ) $d400 + c! ;
create vtab 0 c, 7 c, 14 c,
: voice ( v -- reg ) vtab + c@ ;
\ start a note: hi freq, wave, a/d
: note ( freq wave ad v -- )
  voice >r
  r@ 5 + sid!  0 r@ 6 + sid!
  dup r@ 4 + sid!  1 or r@ 4 + sid!
  0 r@ sid!  r> 1+ sid! ;
: sid-init $d400 25 0 fill
  8 3 sid! 8 10 sid! 8 17 sid!
  15 24 sid! ;
: sid-off $d400 25 0 fill ;

\ ---- vic set-up and restore ----
variable old-d018
variable old-d020
variable old-d021

\ copy the rom upper-case letters,
\ digits and symbols (chars 0-63)
: copyrom irq-off
  1 c@ dup $fb and 1 c!
  $d000 cset 512 move
  1 c! irq-on ;

: vic-game
  $d018 c@ old-d018 !
  $d020 c@ old-d020 !
  $d021 c@ old-d021 !
  0 $d015 c!  0 $d01d c!  0 $d017 c!
  0 $d01c c!  0 $d01b c!
  $dd00 c@ $fc and $dd00 c!
  $38 $d018 c!
  11 $d020 c!  0 $d021 c! irq-off ;

: vic-forth irq-on
  0 $d015 c!
  $dd00 c@ 3 or $dd00 c!
  old-d018 @ $d018 c!
  old-d020 @ $d020 c!
  old-d021 @ $d021 c!
  sid-off  0 $c6 c! ;
