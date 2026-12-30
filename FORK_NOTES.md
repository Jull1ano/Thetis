# Jull1ano fork of Thetis

Branch `aether-ui` (from `native-scaling`, 2026-11-14): the AetherSDR look and the updates after it, built as its own
app (checkout `thetis-aether`, launcher `run-thetis-aether.bat`); `native-scaling` stays as it was.

## aether-ui changes

- One button style for every group (the ham bands' way): the bar face with its subtle #304050 edge, AetherSDR's
  blue hover and pressed; on: green for the noise reduction / DSP buttons, blue for the others, red for MOX / TUNE.
  Buttons with the skin's own mouse-over picture no longer get the fork's 10 % white hover on top.
- Setup and the other windows keep their classic look: the theme's drop-down list colours and frame-less group
  boxes apply to the skinned windows only (the console, Andromeda's pop-ups).
- Ham + SWL bands together (Setup > Appearance > General > Receive (fork), on by default): the SWL (broadcast) bands
  under the ham bands, as the two groups of AetherSDR's band bar, with as much space between the groups as the
  room under the ham buttons allows (up to 12 px); where the SWL buttons do not fit above the mode buttons, one page
  at a time as before. VHF+ shows its own page; the collapsed view is unchanged. Placed by `forkPlaceBandPanels`
  after every layout and band page change, by the buttons (the panels have empty margins; the mode panel has a
  hidden control over its buttons).
- FM filter by hand: an edge dragged on the spectrum (mirrored, as in AM) or the Width slider sets it, kept centred;
  2.5k / 5.0k (and Setup's FM RX high cut) put it back to deviation + high cut. Kept across mode changes; a start
  begins at the deviation's width. Before: locked to deviation + high cut. Test hook `THETIS_HIDPI_OPEN=fmtest`.
- Memory window: never narrower than the fields under the grid (a saved 853 px window cut Name and Comments off).
- Pause (P, and a button above Power), as AetherSDR's: the spectrum and waterfall stop taking new frames and keep
  the last ones (the display pump skips GetPixels while paused), so signals can be compared while switching
  antennas. The receivers stop too: their DSP channels off as Power off does it (RX1, its sub-receiver, RX2) and the
  audio mixer no longer waits for them, so no audio and no demodulating in the background; the radio keeps streaming,
  so a resume is at once. Resume: the channels back on, the trace glides from the frozen frame to the live one over
  450 ms (smoothstep). The waterfall stops too (Display.ForkFrozen: no new rows while paused; it used to repeat
  its last row, streaks) and goes on under the frozen rows at resume. Power off, MOX and TUNE end a pause. P was
  Thetis' default XIT-down key (Setup > Keyboard can give XIT down another key).
- The three band / mode groups 12 px apart: the mode buttons move down into the free space under them when needed.
- Value boxes (tune step, quick memory, band stack) in AetherSDR's value colours (skin xml); the slider knob a vector
  circle (14 px, lighter under the mouse; ForkTheme <Slider>); the console's number boxes' up / down buttons drawn as
  the drop-downs' arrow (Setup's untouched); the band text under each VFO as tall as its TX button, text centred.
- Boxes in line: the band text and its TX button, the quick memory box and the VFO lock buttons, the tune step box
  and its - / +: as tall as the buttons (or as the text needs), centred on them, the text in the middle. The centring
  is in the window's frame (ForkBoxBorder handles WM_NCCALCSIZE: the room above and below one text line), recalculated
  once the hook attaches (the skin is applied before the console's windows exist).
- The two-line labels Tune Step, Band Stack and VFO Lock 1 px smaller with no background of their own, the boxes in
  front of them (`forkThemeLabels`): "Tune Step:" covered the quick memory box's top edge once that box moved up.
- TX's own zoom: the TX spectrum (shown while transmitting) took RX's zoom and pan, so zoomed in or panned aside on RX
  the TX signal was off screen or very zoomed. TX now has its own zoom (1x until changed, saved as `option tx_zoom`)
  and is always centred on its frequency (pan 0.5). While transmitting (MOX / TUNE, not duplex) the zoom slider, the
  0.5x..4x buttons (no RX pan centring then) and Ctrl + wheel set TX's zoom; the slider shows TX's zoom during the
  transmission and RX's again after (MoxChangeHandlers).
- RX2's own zoom: Ctrl + wheel over RX2's spectrum, Shift + 0.5x / 1x / 2x / 4x, Shift + ZTB (zoom to band and its
  store / recall) zoom RX2 alone; until RX2 is zoomed on its own it follows the Zoom slider as before. The slider and
  the buttons without Shift are RX1's (and TX's); the pan stays shared. Zooming RX2 in keeps VFO B in view (CTUN).
  Saved as `option rx2_zoom` in fork_band_memory.txt.
- Panning past the received span (SmoothPan.cs): no DDC retune while the mouse drags. Each retune mutes the audio
  for a few ms around the switch (its exact sample is not known), and up to 40 a second (one per 25 ms) were a buzz
  ("brbrr", user 2026-11-15). The analyzer's view stays at the span edge; the display shows the rest of the view
  shifted (spectrum, waterfall rows via the frame's pixel reference, the frequency scale and overlays via
  RXDisplayLow/High), without data where the view has none; the DDC re-centres once at the release or when the mouse
  rests 120 ms. The audio is untouched while dragging; one short soft mute at that re-centre.
- Quick fill after a re-centre (WDSP analyzer.c, `sm_quick_fill`): a frame whose window still holds samples from the
  old LO only covers the old span; the rest waited for a whole window of new samples (262144 points = 1.37 s at
  192 kHz). Those frequencies now come from a short FFT over the newest samples (4096 points and up, the largest
  power of two that fits, 1-3 half-overlapping segments averaged; 10 ms after the marked change skipped), its power
  matched to the main bins' noise floor (narrow carriers read lower and wider until the full window takes over).
  Only pixels without real data get it (av_valid 2), the next quick spectrum replaces it, and the first real value
  restarts the pixel (no averaging / peak hold of coarse values). Plans made in SetAnalyzer (FFTW_ESTIMATE).
  Calmer since 2026-11-15 01:3x: 5 to 8 Welch segments, and each quick value blended in dB with the pixel's previous
  quick value (70 % kept). Only a pan's re-centre uses it (SetAnalyzerQuickFill armed around panRetune; each LO event
  carries the flag): after a band change the full spectrum comes at once, as before (the user called the morphing
  coarse spectrum after a band change "weird movement", as in AltSDR rc28). Since 01:4x: any other LO change (a band
  change, a tune) shows one FFT of half the window once half a window of new samples is in (0.68 s instead of
  1.37 s at 262144 / 192 kHz), Welch-averaged over all samples since the change (since 01:5x: a single FFT of the
  newest 0.34 / 0.68 s made a station's sidebands "dance" faster for the first second), no blend, then the full window takes over
  (user: "when changing band, cut the time in half"). Since 01:4x: from a quarter window (0.34 s), then half (0.68 s),
  then full (1.37 s). At each stage change (also the first trace after the flat floor line) the panadapter trace
  glides from what it showed to the new values, AltSDR's antenna fade exactly (SpectrumView::antennaFade): the shown
  trace's mean speed is tracked at every publish (dB/s, 60 ms smoothing); at a stage change the glide starts from the
  trace shown last at the time it was shown (a running glide continues, never restarted from rest); its length is
  2 / rate (rate = speed / gap) within 0.1-0.45 s (0.3 s from rest) and w = 1 - (1-x)^2 (1 + (2 - slope) x) with the
  start slope rate x length (0..3) and end slope 0. A band change's first stage starts from rest (the hold publishes
  nothing, so the trace counts as still). Since 02:0x a band change (a jump past the whole span, not a pan) holds the
  old band's trace on screen, frozen as in the original Thetis (SetPixelRef realigns without publishing), and the
  first new frame glides in from it screen to screen; smaller jumps keep showing what is still valid. Since
  2026-11-15 11:0x (done by the AltSDR session while this one was offline; user: "i want exactly as altsdr does it",
  after OBS videos of both, D:\Videos\OBS\demo): a band change is AltSDR's jump hold - SetPixelRef publishes the
  realigned state at once (all invalid: the flat floor line; the old band's trace is gone, it no longer slides onto the
  new scale), the event is ev_qf 3 (no quick fill steps), band_jump suppresses every glide, and the new band's first
  full-window frame (1.37 s at 262144 / 192 kHz) shows at once, its pixels starting the averaging over (a little
  grassy, then settling, as AltSDR). Tunes inside the span (mode 2) and pans (mode 1) are unchanged. The user accepts
  the longer wait ("that's fine too if that's the last resort"); AltSDR's 1.0 s cap with a coarse frame was left out
  so nothing changes after the first frame. Since 11:1x the same for a pan's re-centre and a tune (also the AltSDR
  session; user, OBS video ...-PAN.mp4 with AVG off at 192 kHz: the quick fill's carriers grew and its shapes "danced
  backwards" for a second; asked, the user chose "Wait, then show at once"): sm_quick_fill draws nothing for any LO
  change, so the newly uncovered part stays the floor line until a full window covers it (about 1.4 s at 262144 /
  192 kHz, 0.7 s at 384 kHz; a smaller FFT shortens it), then shows at once. Reverted at 11:2x (user: "wait is
  insanely long, lets switch to calmer"): pans and tunes have a calm stand-in again - ONE fixed size (the smallest with
  16 bins in a pixel, e.g. 16384 at 192 kHz and ~230 Hz / pixel: 85 ms), Welch-summed over every sample since the
  change (qf_acc: one FFT per new half segment, so its motion only settles, never steps or dances), noise-matched (the
  carriers 10 log(size / Ls) dB low until the full window, ~12 dB there), no 70 % blend with the last value (signals
  grew in), shown at once on its first frame, and the glide only at the hand-over to the full window (the carriers
  rise smoothly). Band changes keep AltSDR's jump hold (no stand-in). BOTH REVERTED at 11:2x (user: "still wait and
  see flat line, can you pls revert 2 steps back ... the band changing is good, but lets revert the pan movement as it
  was"): analyzer.c / .h are 798afab's again - pans and tunes use the quick fill as before (growing sizes, 70 % blend,
  glides between stages), band changes keep the jump hold. The first version (cubic ease-out from rest at every stage)
  lurched:
  "speeding up then resuming at normal speed". The averaging is untouched; the waterfall gets the frames as they are.
  Asked the AltSDR session first: AltSDR retunes while dragging with ~18 ms mutes; its short windows (33 ms) fill
  fast; it once showed coarse frames after big jumps and the user called that a bug (rc28), so it waits instead.
- Its own settings and skins: `%APPDATA%\OpenHPSDR\Thetis-aether` (a first start copies Thetis-x64 there once) with
  its skins in `Thetis-aether\Skins` (the skin list, export and downloads); the original Thetis keeps Thetis-x64 and the
  shared Skins folder (user, 2026-11-15: the original took the fork's skin and cyan colours from the shared settings).
  `-datapath:` still picks any folder. The skin generator writes to `Thetis-aether\Skins\AetherSDR Style`.
- One gap between neighbours (`forkGaps`): buttons, drop-downs and boxes side by side that touch or overlap (Rx Ant |
  Save | Restore, VFO lock A | B, AGC | ATT, the FM row, RX2's mode rows) get the SPLT | A > B grid's gap, measured
  from it; the row keeps its outer edges, the px come from the controls with room around their text (one each in
  turn), else the row ends further right where nothing is in the way (with the label over the moved control). Run
  after every layout change; rows placed over each other on purpose are left alone. Log lines "gaps: ...".
  Every pass starts from the controls' own sizes (2026-12-02): before, each pass shrank from the last result, and
  Thetis' layout (Expand puts Power / RX2 back, Collapse puts RX2 over Power) made the next pass shrink them again
  - Power and RX2 ended ~30 px narrower, band / mode buttons 4 px. A refit picture keeps its icon / label at its own
  proportions (only the plain frame middle is stretched or squeezed). Test hook THETIS_HIDPI_OPEN=gapdrift.
  A button made narrower gets its skin pictures cut to its new width (`Skin.ForkRefit`, nine-slice): the rounded
  ends and side edges kept pixel for pixel, only the middle squeezed (before: the old-size picture drawn centred,
  its side edges cut off).
- One edge for every box: Thetis runs without visual styles, so a single-line box (FixedSingle) draws its grey
  #646464 border inside itself; the theme gives the value boxes a 3D border (a window frame) that the fork paints
  as the subtle edge. Number boxes draw a 1 px #abadb3 border in their client area: painted over after they paint.
- Faster start with a big skin (Skin.cs): every picture was decoded, re-encoded as PNG and hashed at every skin load,
  and resizeImage drew a resized copy it then threw away. The cache key is now the MD5 of the file's bytes, a picture
  is decoded only once, and the wasted draw is gone: AetherSDR Style (1289 pictures at 200 %) 3.4 s -> ~0.7 s.
- The CPU usage counter (status bar CPU %) made on a worker thread: making it took 4.6 s of every start; the CPU %
  shows once it is ready.
- Multicore JIT (Program.cs): each start records the methods it compiles, the next one compiles them on the other cores
  ahead of use. Profile per exe folder in `%LOCALAPPDATA%\OpenHPSDR\ThetisForkJit`; `THETIS_NO_MCJ=1` switches it off.
  Start to the main window, no radio, warm: 8.4 -> 7.7 s (both twice). The whole round: 12.8 s -> 7.7 s; left: the
  Setup window 4.5 s (its controls 1.3 s, applying the saved settings 2.7 s), DSP 1.1 s, radio 0.7 s.
- The skin load at start (1.33 s for AetherSDR Style, the biggest part of applying the saved settings): 97 of its
  1289 pictures were 10240 x 2944 / 6400 x 2944 px (7.3 GB of pixels decoded at every start): make-aether-skin.py read
  the sizes of controls the designer does not size from the installed skins, its own output first, so they doubled
  at every run. The generator skips its own skin now; regenerated: 35 MB of pixels. The skin folder is also listed
  once per load (it checked each picture's file on disk: 3930 checks, 148 ms). A picture file changed since the last
  load maps to its new contents (upstream kept the first hash it saw for a path). Decoding the pictures on other
  threads was tried and dropped: GDI+ decodes under one lock (many threads at the load: +4.7 s; one thread from the
  start: +2.6 s).
- With Discord off, its callsign check (the country label on its Setup page) runs once the console shows (289 ms).
- Start to the main window, no radio, warm, after all of the above: 6.5 s (twice); applying the saved settings
  2.6 -> 1.4 s. Left: the Setup window's controls 1.3 s, the radio list 0.27 s, the display engine 0.2 s, 22 VAC
  settings 0.24 s (each `Sleep(10)` in WDSP rmatch.c, waiting for audio that does not run yet), DSP 1.1 s, radio 0.7 s.
- Start-up times saved as text: `%TEMP%\thetis-fork-startup.txt` (each step of Thetis' own start-up log, its offset and
  ms), written when the start finishes, so a slow start can be read afterwards; also the steps up to the finder
  (PortAudio wait, ASIO page, CPU counter) and, after the start, "Power on" and the "first spectrum frame".


Based on Thetis v2.10.3.15 (ramdor/Thetis). Branches:
- `smooth-pan-drag`: AltSDR-style spectrum handling (pan, zoom, retunes).
- `native-scaling`: `smooth-pan-drag` + native high-DPI (crisp at 200 % on a 4K monitor).

## What changed

**Drag anywhere to pan** (RX1, CTUN on, click tune mode off) — `Console/SmoothPan.cs`
- Left-press on the spectrum or the waterfall outside the RX passband and move 3 px or more: the
  spectrum follows the mouse 1:1, the VFO keeps its frequency. The top drag strip does the same.
- Released before 3 px: a click, tunes the VFO to that point (as before).
- Inside the passband (RX1 and RX2, from the VFO line to the far filter edge): a click moves nothing - stock
  Thetis put the VFO's zero beat on the mouse ("CTUN: ignore 0 beat" unticked) and dragged it with every pixel of
  hand jitter. A move of 3 px or more drags the VFO, from the press point (no jump). Shift + passband: moves the
  filter (as before). The filter edges stay filter drags. (2026-11-20)
- The cursor over that zone is a small black four-way move cross with a thin white rim (drawn, 32 px frame at 100 %, scaled
  with the DPI) instead of the stock NoMoveHoriz left-right arrow that read as "resize"; the edges keep the
  left-right resize arrow, a press / drag shows the grabbing hand (as before).
- The view first moves inside the DDC span (display only: no radio change, no audio change). When its
  edge leaves the span, the DDC is re-centred on the view, at most every 25 ms, exact final value on release.
- No inertia: the view stops where the mouse lets go.

**Ctrl + mouse wheel zoom** around the cursor: the frequency under the cursor stays put; one notch
changes the span by 2^(1/3) (about 26 %). Display only, never retunes.

**Spectrum keeps its shape** — WDSP `analyzer.c` (smooth pan / retune)
- Pan and zoom no longer restart the analyzer (before: one full FFT refill per step, about 0.7 s at
  262144 points / 384 kHz, so the display froze while dragging).
- The averaged trace is kept in absolute frequency: pans, zooms and DDC retunes shift or rescale it
  instead of smearing old data at the new position. Areas without data show the noise floor until
  real data arrives.
- Each DDC retune is marked in the sample stream; samples taken before the retune inside an FFT window
  are frequency-rotated onto the new LO, so frames stay valid while the DDC moves.
- Waterfall rows carry the view centre, so old rows move with a pan too.

**Audio during a pan retune** — WDSP `shift.c`
- Before: the WDSP shift changed at once, the DDC a few ms later, so each retune played a few ms at the
  wrong frequency (a click / chirp per mouse move).
- Now the shift changes at the input sample where the new DDC frequency is expected
  (`SetRXAShiftFreqAt`), with a short soft mute (default ±1.5 ms + 1.5 ms ramps) around it to cover the
  network timing uncertainty.

## Native high-DPI (branch `native-scaling`)

Upstream Thetis is DPI-unaware: at 200 % Windows draws it at 1920x1080 and stretches the bitmap, so
text is soft and the spectrum line is a blurred staircase. The fork runs system DPI aware when Windows
scaling is above 100 % (`Console/HighDpi.cs`, entry point `Console/Program.cs`):

- WinForms scales the layout; the console's own resize code, the skins (positions in 96 DPI units),
  status bar widths, mouse distances, the VFO digit boxes and Setup's window size were fixed for it.
- Direct2D spectrum / waterfall: fonts scaled; hairlines (grid, cursor) are one device pixel; wider lines
  keep their designed weight; the waterfall adds 2 pixel rows per update at 200 % so it covers the same
  time.
- Smooth spectrum line (Setup > Appearance > RX Display > Smooth, next to Line Width; on by default):
  one anti-aliased polyline through the column centres at sub-pixel heights with round joins, the way
  AltSDR, NereusSDR and AetherSDR draw it. Line Width is then in screen points (1.0 = 2 device pixels
  at 200 %, the same as AltSDR's 1 px stroke; 0.1 steps in between look right too, since the edge is
  anti-aliased). Upstream drew each segment on whole pixel rows, so 1 looked thin and jagged and 2
  heavy. It follows its own anti-aliasing, not Setup > Display > Anti-aliased. Off: the upstream line
  (width in device pixels). `THETIS_SMOOTH_TRACE=0/1` overrides the saved choice. No measurable CPU
  cost (about 66 % of one core either way at 4K, 60 fps). Measured on screenshots, the line is as wide
  as AltSDR's at 1; Thetis' trace looks bolder only because its noise zig-zags taller.
- FFT Smooth (Setup > Appearance > RX Display, in the row above Active Peak; 0 = off, 0.1 steps up to 16),
  after AetherSDR's: each drawn point becomes a mean of its neighbours within that many screen points on
  each side, in linear power, then back to dB (so the noise floor stays where it is). Unlike AetherSDR's
  flat window it uses a triangular one (a wider flat window is not always smoother: 1.0 came out rougher
  than 0.8), and up to 0.5 it blends the raw trace with the 0.5 result in dB, since linear averaging fills
  the deep noise dips at once. So the effect grows steadily from 0: on test noise the roughness goes 6.0,
  5.0, 4.1, 3.2, 2.4, 1.9 dB for 0 ... 0.5 at 200 % and keeps falling. Display only (trace, fill, peak
  markers): the noise floor estimate and the waterfall are unchanged. Saved as `hidpi_fft_smooth.txt`.
- Slider handles (Pan, Zoom, AF, AGC Gain, Drive ...): the skin's handle images are 96 DPI pixels; drawn
  scaled like the original shows them (9 x 20 -> 18 x 40 at 200 %, nearest pixel, so crisp).
- Base text size: the original at 200 % is drawn at 96 DPI and stretched by Windows; the stretch blurs the
  text, which then looks heavier and about 2 px taller than the same font drawn sharp (measured: 18 vs
  16 px, 16-20 % more ink). Default here is 0.75 pt larger on the 8.25 pt base (`HighDpi.TEXT_BASE_BOOST`,
  `THETIS_TEXT_BOOST=<pt>` to compare); +1 / +2 add to it. Text in a fixed control still only grows as far as
  it fits.
- Windows WinForms does not scale (no AutoScaleMode: Equalizer, XVTR, Filter, CW edit, input box, progress,
  splash; or the .NET 1.x AutoScaleBaseSize: Diversity, CAT tester, CWX) are scaled right after
  InitializeComponent, before a saved size is restored. Diversity used to open bigger on every reopen: its
  load-time scaling came after the restore (the original grows too, by 1.2 per reopen at 100 %).
- Font-scaled windows (AutoScaleMode.Font, most dialogs) lay out at their font's height ratio, about 2.17
  wide at 200 % instead of 2: 8 % bigger than the original, with the text relatively smaller in them. When
  such a window opens its layout is brought to exactly the DPI scale (bounds only), and the text pass no
  longer rescales a window with its text. Windows are prepared from a WH_CBT hook at activation, before
  their first paint (the Application.Idle watcher stays as a fallback). Measured on the sweep: Memory,
  PureSignal, About, Finder, Path Illustrator open within 6 px of the original's size.
- Saved window sizes are restored and saved in the window's own scale (`HighDpi.FormScale`), and never
  larger than the screen.
- A fixed-size label whose text changes later ("AGC Gain: 120") is fitted again on every change.
- The base text boost (+0.75 pt) is for the small UI text only: full at 8.25 pt, none from 11 pt (the
  Finder's 12 pt list is the original's size again). Finder opens at least 400 x 520 units.
- Edit fields get an inner margin on the side their text sits (4 units right for numbers, 3 left otherwise)
  where the text shown has room, re-checked on every change; a spin box too narrow for its number plus the
  margin ("2800" in TX filter High) grows up to 4 units to the left, where nothing else sits;
  drop-down lists draw their text with the same left padding. Equalizer: the window fits its contents,
  the same margin below as on the left.
- VFO band text ("60M General RX") keeps at least 4.5:1 contrast: the out-of-band grey is darkened to
  half, the dimmed VFO B text lightened just enough (green on grey was 4.0:1 and 1.1:1, also in the
  original).
- Grids (Memory ...): fixed column widths, row heights and header heights are scaled once when the window
  opens (WinForms leaves them at 96 DPI here).
- Meter containers: position and size are stored in 96 DPI units (they were used as pixels: half size); a
  new container gets the default 400 x 200 at this DPI.
- PureSignal (fixed client sizes), Path Illustrator (diagram and label positions drawn in 96 DPI units),
  Wideband (frequency scale strip height), Band Stack, colour palette: scaled.
- Save (memory quick save) is centred like Restore (upstream had TopCenter for Save only).
- Setup sweep (all 70 pages, original vs 4K, plus a list of overlapping sibling controls in both modes:
  148 overlaps only in 4K before, 20 after, none over 2 units): auto-sized check boxes, radio buttons and
  labels were laid out as if their text were twice as large and covered their neighbours ("RX1 Sub" ->
  ":1 Sub"); they now get the size their text needs. Setup's own placements in 96 DPI pixels (45, per
  radio model: Alex HPF/LPF, the Hardware radio list ...) scaled. Colour buttons (swatch and arrow), the
  gradient editor (markers, labels, mouse) and its preset picker, info icons and list columns scaled.
  `THETIS_HIDPI_OPEN=setupsweep` + `THETIS_HIDPI_SWEEPDIR=<dir>` captures every page and writes the overlap
  list; `THETIS_HIDPI_DUMP=<control>` logs a control's bounds tree.
- Window positions and sizes are saved in 96 DPI units, so one settings database works in both modes.
- Off: command line `-nohidpi` or `THETIS_HIDPI=0`. At 100 % scaling nothing changes.
- Text size: Setup > Appearance > General > High DPI (fork): Default, +1, +2 (one point each on the
  8.25 pt base font, used at the next start; saved as `hidpi_text_size.txt` in the settings folder).
  Every form gets it when it opens. Text in a fixed-size button or label takes the largest size that
  still fits on as many lines as before; an auto-sized check box or label stops before it would cover
  a neighbour; group box titles stay on one line; edit boxes, combos and lists grow one step at most.
  Font-scaled user controls inside the console and Setup (the info bar ...) keep their size; a dialog
  that scales by font (Finder ...) grows as a whole. The VFO digits, the meter text and the info bar's
  Feedback / Pure Signal labels keep their own sizes.
- Dialogs fixed for 200 %: CWX (an old AutoScaleBaseSize form, and its hand-drawn key area), Finder
  rows, owner-drawn list rows (Setup > Appearance > Meters/Gadgets), the colour buttons' drop-down
  palette (hand-drawn in pixels), Band Stack 2 (fixed 256 / 512 px widths; the form scales by its font,
  about 2.17 at 200 %, so its width now comes from its laid-out controls).
- `THETIS_HIDPI_LOG=<file>` logs the DPI work; with `THETIS_HIDPI_LOGFIT=1` also every text fit.
  `THETIS_HIDPI_OPEN=setup:<tab>:<tab>[:<button>]` / `cwx` / `finder:<text>` / `bandstack` /
  `menu:<menu item name>` opens that window after start, a button name clicks it (a colour button opens its
  palette); used for captures (build-tools: capture-thetis.ps1 -AlsoTitle "<other>" grabs the window).

## Flatten (Setup > Appearance > RX Display > Noise floor (fork), default 50 %)

AetherSDR's Flatten (`AnanPanView.h` `flattenNoiseFloor()`, fdb4c60e): the noise floor's grass drawn shorter without
smoothing across frequency. Every point keeps its frequency; points near the floor are pulled towards it vertically
(50 % = half as tall), smoothly less so further out, and points beyond about three knees (signals) are left exactly
as they are. The floor is the lower quartile over a 5-block window (block = 1/48 of the width) moved up to the
noise's middle; the noise spread is the median over the blocks, followed over frames per receiver. After FFT Smooth
when both are on, into its own buffer (never in place). Display only: the noise floor estimate reads the raw copy,
the waterfall is not changed. `build-tools/test-fft-flatten.ps1` calls it on synthetic spectra: grass 0.82 dB ->
0.41 (50 %), 0.25 (70 %), 0.17 (80 %); carrier, SSB and AM levels unchanged; the few neighbour-order flips are
between points within 0.01 dB of each other (80 %). Saved in `hidpi_fft_flatten.txt`.

## Sharp QuickRecall arrows (high DPI)

The QuickRecall buttons (< V > next to Save / Restore) take 20 x 20 px skin pictures, which came out blurry when
stretched to their 200 % buttons. At high DPI each picture is redrawn at the button's own size (`HighDpi.ArrowShape`,
`HighDpi.CrispArrowImage`, called from `Skin.SetupQuickRecallImages`): the face's rounded rectangle (its sides and
corner radius measured where the face mask crosses half way, median per side) with a one-screen-pixel edge, the
skin's own face shading scaled smoothly inside it, and the triangle as a vector shape in the glyph's colour. The
triangle's place and size come from the glyph's coverage moments (area kept); the old glyph is filled in from the
face along its gradient first. Shape and outline are measured once per button from its first picture, so nothing
moves when it is pressed. A picture without a light glyph keeps the old stretched look; 1x is unchanged.

The pad itself (`ucQuickRecall`) is a font-scaled control that sizes itself to its buttons: at 200 % they came
out 43 px wide (the font ratio 2.167) instead of 40, and the pad ran 4 px past the right border of the VFO
group box. `HighDpi.normalizeNestedFontControls` puts its buttons back on the designer grid at the DPI scale
(`snapToDpiGrid`, edges rounded) and the pad fits itself around them again (`ForkFitToButtons`): 121 x 41 at
354,124 in the 480 x 176 group, 5 px clear of the border (log line `pad ...` with THETIS_HIDPI_LOG).

## QuickRecall list: 30 entries, as tall as its entries

The list (V button) keeps 30 frequencies instead of 16 (`m_nMAXENTRIES`, as AetherSDR's copy of it). Its popup is
as tall as its rows and as wide as its text (`frmQuickRecallPopupList.ForkFit`); it scrolls only when it would
pass the bottom of the screen, and then it is widened by the scroll bar. Before, its height was a fixed
20 + rows x (row + 1) px, so at high DPI it scrolled after 8 rows, and the MHz digits were measured with GDI and
drawn with GDI+ 8 px back, which left a gap at 200 % ("0 .864.000"); now both measure and draw the same way and the
MHz column is at least "88" wide. Under the list, after a line, "Clear history" (as in AetherSDR) empties it, and
a frequency still waiting for its 4 s too; with nothing to clear it is greyed. Test hook:
`THETIS_HIDPI_OPEN=quickrecall:<n>[:<button>[:clear]]` (n entries, list open, the hover on that button, then Clear
history clicked and the list opened again), `THETIS_QR_ROOM=<px>` pretends the screen ends that far below the button.

## Button hover (10 % white)

Every button (Button, or a check / radio box drawn as a button; not FlatStyle.System) gets 10 % white over it while
the mouse is on it and it is enabled, on top of what the skin draws (OE3IDE-TheBlue only adds a 1 px light edge).
`ForkHover` in HighDpi.cs finds the button from WM_MOUSEMOVE (an application message filter), so every window and
buttons made later get it; it draws in the button's Paint event. The QuickRecall arrows at high DPI get it inside
their rounded face only (`HighDpi.ArrowFacePath`). On at 1x too. First 20 %; the user chose 10 % (`ForkHover.ALPHA`).

## Memory window: back / play / next (as AltSDR's MEMORY tab)

A bar right under the window's top (`Memory/MemoryForm.Fork.cs`), sized and drawn as AltSDR's: back, play, next
(24 x 17 px at 100 %, 3 px apart, at the grid's left edge; a 1 px border that lights under the mouse, a dark ring, a
dark bevelled face, play green, stop red), "n / N" (current row / rows) 8 px after them, and SLOW.

- Back / next: the previous / next row with a frequency becomes the current one and is tuned, as a click on the
  row's header (without "Close after selection"); round at the ends; the grid's order as shown (a column sort
  reorders the list itself).
- Play: a slow seek. From the row after the current one each memory with Scan ticked is tuned in turn (the grid's
  current row following) until one has a signal; it stays there with play lit, and play again goes on to the next
  one with a signal. While it steps play is a red stop, which stops on the memory it is on; play then goes on from
  that memory. While a seek is on, back is its BACK (the previous memory, stopped there) and next its FORWARD (on
  to the next memory; when stopped, the next memory, still stopped). Round at the end. A hand tune, a memory
  picked, TX or closing the window ends the seek; with the radio off it does not start.
- A signal: with SQL on (not FM) the RX1 meter at or over the squelch level; otherwise the passband SNR (the info
  bar's PB SNR: meter against the display's noise floor) 6 dB or more (`Console.ForkSignalMargin`). Each memory:
  400 ms to settle, then readings 60 ms apart for 240 ms (about 0.65 s a memory), all averaged; with no noise
  floor reading in 2.5 s more it is passed over.
- SLOW (saved in `fork_memory_bar.txt` in the data folder, off by default): readings for 1 s (about 1.4 s a
  memory), so a weak signal is averaged longer too; it applies to a running seek at once.

A memory or QuickRecall jump now lands exactly on its frequency (`Console.ForkJumpVfoA`). With CTUN on and Setup's
"Click Tune Drag" + "limit to the spectral area" on, a jump to a frequency outside the view but less than 0.5 MHz
past its edges was left at the view's edge (memory 0.531 MHz -> VFO 0.483844); now the view re-centres on it, as
a CAT jump does.

Test hook: `THETIS_HIDPI_OPEN=memnav:<row>:<action>,<action>...` (the window open, that row tuned, then one action
a second: next / back / play / stop / slow / vfo (1 kHz up, as a hand tune) / w, the state logged);
`THETIS_SEEK_FAKE=<row>,<row>` makes those rows the ones with a signal; `THETIS_SEEK_MARGIN=<dB>` sets the margin.

## Skin "AetherSDR Style"

A Thetis skin (no code) in AetherSDR's look, made by `Skins/make-aether-skin.py` from AetherSDR's own styles
(BandBar.cpp, the applet buttons, default-dark theme): mode buttons teal (#a8e8d0 text, teal when on), ham bands
and filters grey-blue (blue when on), SWL bands amber (#ffcc66, amber when on), NR / ANF / NB and the other DSP
buttons green when on, MOX / TUNE amber edged (red when on), the rest dark navy with a blue "on"; hover and
disabled states; AetherSDR's sliders (4 px groove, round light handle); a dark navy window; text colours, flat dark
combo boxes and number boxes from the skin's xml. Pictures are drawn at each control's 200 % size (crisp at 4K,
scaled down at 100 %), opaque (Thetis paints selected buttons' back colour yellow behind them).

    python -I Skins/make-aether-skin.py "%APPDATA%\OpenHPSDR\Thetis-aether\Skins\AetherSDR Style" "Project Files/Source/Console" "%APPDATA%\OpenHPSDR\Skins"

(into aether-ui's own skins folder; the last folder only lends the sizes of controls the designer does not size)
then Setup > Appearance > General > Skins > AetherSDR Style.

The skin's xml also has a `<ForkTheme>` element, read by `Console/ForkTheme.cs` (other skins have none, so Thetis
looks as before with them; the original Thetis ignores it):
- `GroupBorder` 00000000: the frames (VFO A, VFO B, RX1 Meter, the Signal / Fwd Pwr box ...) keep their title, the
  border is not drawn (`GroupBoxTS.OnPaint`); another colour draws it in that colour.
- `BoxBorder` / `BoxRadius`: text, picture and number boxes get a 1 px rounded edge in that colour instead of the
  bright one (their window frame repainted, WM_NCPAINT; number boxes after they paint).
- `Combo`: every drop-down on the console drawn the AetherSDR way (`ForkComboPainter`): a flat rounded face, a 1 px
  edge lit under the mouse / open / focused, the text, a small arrow, no button; the open list in the theme's colours.

The Setup colours that go with it (VFO, band text, spectrum grid / labels / VFO line / passband, cursor readout,
multimeter, status bar; the trace and fill are left alone): `Skins/set-aether-colours.py <Thetis data folder>`
with Thetis closed (back the database up first).

Fixed on the way: skinned radio buttons (mode, band, filter) stayed in their mouse-over picture after the mouse
left (Skin.cs never hooked MouseLeave for them; no skin had mouse-over pictures before). The S-ATT number box and the
ATT drop-down share one place; at 200 % the box was a few pixels wider and its light edge showed; it now keeps the
drop-down's left edge and width (`forkTieAtt`).

## Skin "ThetisART" and the SDRuno look (2026-12-30)

"AetherSDR Style" with the spectrum and waterfall of the user's ArtSDR in its SDRuno colours (black, deep blue, violet,
magenta, orange, white). Choose it in Setup > Appearance > General > Skins. The console's buttons are the same.

    python -I Skins/make-thetisart-skin.py "%APPDATA%\OpenHPSDR\Thetis-aether\Skins"

copies AetherSDR Style (made first), draws the spectrum's background (`picDisplay.png`: dark blue-grey, darker downwards,
the left and top edge fading to black) and adds `<ForkTheme><Colours>` to the xml.

A skin's own colours (`ForkSkinColours`, `Setup.forkSkinColours` in `ForkLook.cs`):
- `<Colours>` names Setup controls and their values as the database writes them. Only the 29 controls in
  `ForkSkinColours.Names` are allowed (spectrum colours and alphas, the gradients, the SDRuno look, the three waterfall
  palettes, the SNAP colour).
- Choosing such a skin keeps what is in the controls and puts the skin's colours there; choosing a skin without
  `<Colours>` puts back what was there before. All skins without `<Colours>` share one set, as in the original.
- What the user changes while the skin is on is kept for that skin; "Skin's own colours" (RX Display) puts back the
  colours it came with. Sets: `fork_skin_colours.txt` in the settings folder (skin, control, value; the shared set has an
  empty name). The hidden box `txtForkLookSkin` says in the database which set is in the controls, so the two always go
  together. Cancel restores the skin and its colours from the database (`forkAfterCancel`).

The SDRuno look works with any skin (Setup > Appearance > RX Display > "SDRuno look (as ArtSDR)"):
- "Spectrum fill": the fill under the trace takes the gradient by the level over the noise floor (20th percentile of the
  drawn spectrum, smoothed, steps of 0.25 dB): the noise is deep blue on every band and at every dBm scale. ArtSDR itself
  colours by height, but its automatic scale keeps the noise at about 10 % of the height; the mapping (noise at 10 %, 88 dB
  for the whole gradient, Shift -13 %) gives the same colours. With it the VFO line is drawn over the fill too.
- Palette "SDRuno" in the waterfall palettes (RX1, RX2, TX). With the waterfall AGC on the levels follow the noise floor of
  each row (first colour 10 dB under it, Range 49 dB, Shift 15 %, the AGC offset counts), also with "use spectrum min / max"
  ticked: the user's 94 dB spectrum scale would leave only blue. With the AGC off, and on TX, it goes from Low to High.
- The TX spectrum's fill keeps its own colours.

Test hooks: `looktest` (skin there and back, changes kept, reset, Cancel; ends with ThetisART saved), `skinset:<skin>`.
A made-up band (`snapshow`) draws a waterfall too now. Checked with it: RX1, RX2, and a copy of the user's settings.
CPU with the made-up band: 26 % of a core with AetherSDR Style, 30 % with ThetisART. Not seen on live signals yet.

## Band-aware tuning (Setup > Appearance > General > Receive (fork), on by default)

As AltSDR: tuning by hand (spectrum click / drag, mouse wheel, keys, typing a frequency) into another band
selects the mode last used in that band, the first time AM on LW/MW, the SW broadcast bands and WWV, LSB on
160/80/40 m, USB on the other ham bands (general coverage keeps the mode); and the tune step last set in that
band for that mode, the first time 9 kHz on MW AM (10 kHz in the US region) and 5 kHz on SW broadcast AM.
Band buttons, band stacks, memories, spots and CAT keep their own mode; never during TX. Saved in
`fork_band_memory.txt` in the settings folder. Test hook: `THETIS_HIDPI_OPEN=usertune:7.1:7.3:0.999` tunes
those frequencies as if by hand and logs band, mode and step.

Keep CTUN on (same Setup group, on by default): band buttons and band stack entries saved without CTUN no
longer turn it off (drag to pan needs CTUN); the CTUN button still turns it off until the next band change.

NR2 on by default (same group, on by default): Thetis turns NR off itself in FM and, with the digital mode
settings, in DIGU / DIGL, and never back on. In every other mode NR2 comes on when NR is off, after each mode
change and at start, on both receivers; the NR button still turns it off until the next mode change.

NR buttons (as NereusSDR): each NR on its own button, a click switches it on, a second click off, no cycling.
NR1 is the old NR button; NR2 / NR3 / NR4 sit in the free row above NR / ANF / the display mode list, with
the skin's NR button images, and NNR after NR4, up to the end of the display mode list. Where that row has
no room (a narrow window) it hides and NR cycles as before (NR, NR2, NR3, NR4, NNR, off). NR2 on by default
still applies.

Collapse then Expand put the Zoom slider in the middle of the strip, over the NR row (Expand placed it left of
ZTB before ZTB, anchored to the display panel, had moved back), so the row hid: Zoom goes left of ZTB again once
the layout has settled. Test hook `layouttest` (Collapse, Expand, positions logged); `THETIS_NO_AUTOSTART=1` keeps
a test run from powering the radio on.

Gradients (Setup > Appearance > RX Display > Gradients (fork), off by default): "Two-colour fill" and
"Two-colour line", each on its own with its own top / bottom colours, over the panadapter height (the fill
with the Data Fill alpha, the line with the Data Line alpha: strong signals reach the top colour). The
Gradients tab's own gradient wins when it is on. Saved in `fork_display.txt`.

Memory: freq + mode (Receive (fork) group, on by default): a memory recalls its frequency and mode only, as if
tuned there by hand (the step from the band memory); its filter, AGC, power, split, repeater and schedule
settings stay in the memory (every column of the Memory window still shows them) but are not applied. New
memories store no step. A memory's step is never learned as the band's step (the old recall taught 500 Hz
everywhere).

Memory window: rows get their height from the row template before the memories are bound (setting it row
by row re-laid the grid out for each row: 3 s for 76 rows); it opens in about 0.5 s (the original 0.3 s).
The row header is twice the original's width.

Memory window: one left click on a row's header (the small field left of the row) recalls that memory, as
Select or a double click do; every recall from the window centres the view on the VFO (as a right click on
CTUN). Test hooks: `click:<control>:...`, `memrow:<n>`.

## Dragging the dBm scale (2026-12-01)

A left drag on the dBm scale stretches it, as AltSDR rc62: pressed in the upper half it moves only the top, in the
lower half only the bottom (decided at the press; the exact middle counts as the top), and the dBm value grabbed
stays under the mouse. Stock moved both ends together, one grid step per 10 px. A move under 2 px changes nothing
until the first real move; the drag goes on wherever the mouse goes until release (stock stopped off the scale);
the cursor over the scale is the up / down arrow. Stock limits: -200 .. +200 dBm, at least 24 dB apart. RX1, RX2
and the TX scale; Shift still sets the other receiver too; the right drag (top only, stock) is unchanged. Test hook
THETIS_HIDPI_OPEN=scaledrag.

## VFO digit hover (2026-11-25)

The digit under the mouse (and the mouse wheel step it picks) comes from where the VFO boxes really draw their
digits (EM_POSFROMCHAR of the big box and the small 100 Hz .. 1 Hz box), no longer from GDI+ MeasureString widths
minus a guessed 2 px border, which drifted left of the GDI-drawn digits at high DPI (by up to half a digit at the
1 kHz digit). Each digit owns its character cell; on the decimal point or between the big and the small digits
the nearer digit wins; left / right of the digits and the 10 MHz digit: none (as stock). The highlight is a bar
just ABOVE the hovered digit (the hover panel moved over it), so the mouse pointer no longer hides it. VFO A and
VFO B. Test hook THETIS_HIDPI_OPEN=vfohover (vfohover-*.png next to the log).

## Double-click on the passband (Setup > Appearance > General > "Double-click (fork)", under TX attenuation, on by default)

A double-click on the RX1 passband (inside the filter, on an edge or on the VFO line) sets the filter to the width
chosen for the mode in use, on that mode's filter button as if it were clicked (the closest button if the buttons were
changed since); elsewhere on the display a double-click still sets the squelch. The first click keeps its meaning (a
click inside the passband moves nothing), the second press starts no drag, the VFO ends where it was. One width per mode (fork
options file: `option dbl_filter`, `dblf <mode> <Hz>`); the defaults are the buttons closest to AltSDR's popular
widths: SSB and digital 3 kHz, AM / SAM 10 kHz, CW 500 Hz, DSB 5.4 kHz, FM 12 kHz (the FM filter set by hand).
As AltSDR rc61 (2026-11-20). That Setup page now scrolls: it was too short for "Receive (fork)", whose last
options (NR2 by default, Memory freq + mode, Ham + SWL together) were cut off at the bottom.

## SNAP: a click goes to the signal (Setup > Appearance > Snap, on by default)

As ArtSDR / AltSDR (rc100 - rc103.8), 2026-12-29. A left click on the panadapter or the waterfall that tunes to the
mouse (CTUN on, or click tune on) goes to the signal near the mouse instead of the exact pixel:

- AM, SAM, DSB, FM, SPEC: the strongest signal within 8 px of the mouse that stands 10 dB or more over the noise
  floor shown (the 20th percentile of the held levels); its extent is what stands 6 dB over the floor (each side at most
  3 kHz or 0.75 x the filter width); the VFO goes to the extent's middle (a narrow one: its peak), on the tune step
  (steps over 25 kHz: on 10 Hz).
- USB, LSB: the voice the mouse is in (`ForkStationFinder`, a port of ArtSDR's `dsp/StationFinder`: the whole view
  explained by stations, each a block of audio up to 2.7 kHz wide beside its carrier); the VFO goes to its carrier, on
  the tune step from 500 Hz to 1 kHz, else on 500 Hz. A carrier or a tone alone is no station: a plain click. Better than
  ArtSDR's since 2026-12-30: "USB / LSB" below.
- CWL, CWU, DIGL, DIGU: the peak, on the tune step up to 100 Hz, else on 10 Hz (DIG: off the tone by the click tune
  offset, as a stock click). DRM: no snap.
- Shift + click: the signal's own centre, off the step (below). Alt + click: the exact spot, no snap.
- No signal near the mouse: the stock click. Inside the passband a click without Shift still moves nothing.

**Shift + click** (2026-12-30, as ArtSDR's -ui.22 / -ui.23; the ArtSDR session was asked):

- The centre: AM / SAM the carrier, CW / DIG the tone, FM / DSB the middle of the signal, USB / LSB the voice's carrier
  from its pitch, to 10 Hz (below; ArtSDR has no more than the station finder's grid there). A carrier, a tone and any signal under 3 columns wide is
  taken from the FFT's own bins (`ForkSnapFine`), not from the display's columns: the strongest bin within a column and a
  half (3 bins at least), then a parabola through three. To 10 Hz, or 1 Hz when a bin is under 10 Hz (384 kHz with the
  largest FFT: 1.46 Hz a bin). With the radio off or just retuned: from the columns, to 10 Hz.
- It works with SNAP off, with CTUN off, inside the passband and on a filter edge. The press is held (`forkShiftDown` /
  `forkShiftMove` / `forkShiftUp`): let go within 3 px with Shift still down it is the click; moved further it goes on as the
  stock drag (the whole filter, its edge, the spectrum); let go without Shift it is a plain click.
- While Shift is held the line, its tag and the marks show that place, also with SNAP off and inside the passband.
- The next wheel notch goes back onto the tune step (stock `SnapTune`). Shift + wheel is stock too: a tenth of the step.
- The bins come from WDSP's `SnapSpectrumTimeout`, as 0 Beat's, on a thread of their own and only while Shift is held,
  averaged over 0.2 s. Its buffer is never freed: after a timeout the analyzer may still write once.
- `Common.ShiftKeyDown` (GetKeyState) is the state the calling thread has read from its messages; the display thread reads
  none. What is drawn uses `ForkSnap.ShiftShown` (GetAsyncKeyState, and only while Thetis is in front).

**USB / LSB** (2026-12-30, after the user's "the snapping sucks for some freq": a voice ending at 3745 was snapped to 3744):

- The station finder reads the FFT's own bins, in groups of up to 50 Hz, as ArtSDR's does (`ForkSnapFine.takeVoices`: one
  FFT four times a second while SNAP, Marks or Shift is on in SSB). It was given the display's columns before, 70 to 90 Hz
  each and averaged: on recordings it found half to two thirds of what it finds now. No bins (the radio off): the columns.
- An edge of a voice must also be a fall of the level, by 40 % of the voice's own height within 250 Hz (`StepHz`,
  `StepPart`, `StepCost` in `ForkStationFinder.find`). A voice wider than 2.7 kHz was cut in two, or its edge put inside it.
- The carrier from the pitch (`ForkSnapVoice.cs`): the harmonics of a voiced sound lie at once, twice, three times ... the
  pitch from the carrier, whatever the pitch is; a comb slid along the spectrum over some seconds of speech fits only on
  the carrier. Worked out for the voice under the mouse only, on `ForkSnapFine`'s thread, from the last 4 s of the band
  (kept in memory, so it is often there at once) and on for 6.5 s. Shift goes there (on 500 Hz when within 20 Hz of it);
  without Shift it only decides between two places of the grid. Not sure: the finder's carrier, as before.
- Measured in Thetis itself, radio off, two recordings of 40 m and 20 m with 13 known stations each (`snapvoice`; 1170 looks
  each, 384 kHz, FFT 262144): placed right 912 and 851 times (from the columns, with the new edge rule: 571 and 656), wrong
  47 and 40. With Shift 84 % and 81 % of the readings lie within 30 Hz of the carrier in the list; many of the others are
  another station of the same contact, 100 to 200 Hz off. The pitch of all 13 at once takes a tenth of one core.
- A pitch reading counts when it stands 1.2 times (3 s: 1.3) over the next best place; another carrier than the known one
  counts once it has stayed 3 s; round places (500 Hz) weigh 1.1; a sure carrier is kept 30 s.
- Known limits: a low voice (under 150 Hz) sent without its lowest harmonics can be read one pitch, some 100 Hz, too far
  into the voice (made-up voices; leaving the missing harmonics out cures it and makes the recordings much worse). A strong
  voice that starts between two stations still remembered takes some 6 s to get its own place (with ArtSDR's rule over 10 s;
  rewarding a steep edge did not help). An FFT with more than 16 Hz a bin gives no pitch: Shift then uses the grid.

What is shown, all in the SNAP colour (default ArtSDR's green, 70 225 110):

- a small triangle over each signal found (the strongest 40 in view) and over it the frequency a click there tunes,
  in kHz ("7015", "14115.5"; 9 px at 100 %). The labels keep clear of each other (over the triangle, right or left of
  it, one or two lines up) and of the frequency scale; where a signal reaches the top its label goes beside the
  triangle, off the signal's own line.
- with the mouse near a signal a 2 px line where a click will tune, through the panadapter and the waterfall, and by
  choice beside it the frequency ("7.120"; the Hz only when they are not 000: "7.120.500"; 10 px at 100 %, no background
  since the evening of 2026-12-30, 12 px on dark green before), or a box
  "CLICK 7.120 AM +46 dB", or nothing. The tag and the box sit at the foot of the panadapter, just over the waterfall,
  clear of the frequency scale (2026-12-30; before that at the top, always with the Hz). The mark under the line gives
  its label up to the tag. No line where a click would not tune to the mouse (CTUN and
  click tune both off, the passband, a filter edge: those only without Shift; the drag strip at the top, a spot, a
  notch, while transmitting) or while Alt or a mouse button is held.

Options (Setup > Appearance > Snap; saved in `fork_snap.txt` in the settings folder): Snap, Mark the signals found,
Show their frequencies, Show where a click will tune (the line only / the line and a CLICK box / the line and the
frequency), The frequency on a plate in that colour (dark text; off by default), Colour.

Buttons (2026-12-30, `ForkLook.cs`): SNAP right of CTUN, Marks in the free row under CTUN; they switch the two options of
Setup and follow them, a right click opens the Snap tab. They wear CTUN's pictures in every skin (`Skin.forkPictures`) and
are plain CheckBoxes, so only `fork_snap.txt` keeps their state. Each works on its own: the marks show with SNAP off too
(ArtSDR hides them then).

How: `ForkSnap.cs`. Each receiver has a `ForkSnapEngine`, fed by `DrawPanadapterDX2D` with the columns it draws
(`current_display_data_copy`, before the visual notches): each column's level held (falling 8 dB/s, moving with the
view by whole columns), the noise floor and, in SSB, the stations. The display thread draws the marks and the line
there (`forkSnapPanadapter`, `forkSnapWaterfall`); `pnlDisplay_MouseDown` asks `forkSnapClick` right after the stock
`adjustForSnapClickTuning`. Frequencies are the ones the frequency scale shows (so in CW the VFO lands where the tone
is heard at the pitch, as a stock click). A signal that goes off the air keeps its mark until its held level has
fallen (some seconds for a strong one), as in ArtSDR. One difference from ArtSDR: the noise floor is the 20th
percentile of the held levels, not of the frame's. With AVG off the noise's own held peaks stand 10 dB and more over
the frame's 20th percentile, so noise was marked as signals (33 marks on a made-up band with one carrier; `snaptest`
shows both). It needs the panadapter: with the display on Waterfall alone
clicks are stock. `class Display` is `partial` now. Small edits in `display.cs` (4 calls), `console.cs` (2 calls, the load, the
test hook), `setup.cs` (1 call).

Test hooks (radio off: a made-up band in place of the spectrum, `ForkSnapTest.cs`): `snaptest` - AM on and off the
step, Shift, Alt, the SNAP and Marks buttons, the tag / CLICK box, noise as with AVG off, CW, USB, LSB, a carrier alone,
RX2, Shift with SNAP off / inside the passband / on an edge / with CTUN off and its drags; it ends
"snaptest ALL PASS" - and `snapshow[:usb][:rx2][:shift]`, the band left up with the mouse on a signal, for a picture.
`snapbins`: a tone fed to WDSP's analyzer with the radio off; the bins and the columns must put it on its frequency.
`snapvoice[:show][:columns]`: speech fed to the analyzer, made up (USB, then LSB) or, with `THETIS_SNAP_IQ` = a 16 bit I/Q
wav|its centre in kHz|U or L|the carriers known in kHz, a recording: how often each station is found and placed right,
without and with Shift. `columns`: with the old source, for comparison.
Not tried on live signals yet, and the real Shift key not either (the tests hold it by `ForkSnap.TestShift`).

## The VFO line

The red line of RX1, RX2 and TX is 1 px wide at 100 % and 2 px at 200 %, on whole pixels, as ArtSDR's (2026-12-30, the
user's wish; `forkVfoLine` in `ForkLook.cs`). Stock: 2 and 4 px, soft on both sides. There is no setting for the width;
its colour is stock: Setup > Appearance.

## Keys

M mutes / unmutes RX1 (as MUT), Shift+M RX2; it comes before the user-defined keys, so M no longer is Band Up
(Thetis' default; give Band Up another key in Setup > Keyboard if wanted). Keypad * still mutes RX1, Alt+M (memory)
and Ctrl+M (MOX) are unchanged. Test hook `keys:M:Shift+M:...` presses keys through the console's KeyDown.

F9 collapses / expands the window (the menu's Collapse / Expand); Ctrl+F9 stays CWX memory 9.

## NNR, neural noise reduction (WDSP 2.11, as in AetherSDR)

Warren Pratt's NNR from WDSP 2.11 (`nnr.c`, `nnet.c`, `nnio.c`, `nnrbypass.c`, the built-in models
`nnr_model_0.c` Standard and `nnr_model_1.c` Premium; `NNET_NSLOTS` 2, as AetherSDR offers), wired into this
WDSP 1.29's receive chain as 2.11 does it: in SSB / CW / DIG a bypass takes the I/Q ahead of the notched
filter, filters it to the model's training band and hands it to the network before AGC, skipping the
demodulator chain up to the pre-AGC noise reductions (so the RX EQ, the notches and a pre-AGC ANF are not
applied while NNR is on); the receive filter (bp1) runs once, right after the network. In AM / SAM / DSB / FM
the network works on the audio after AGC. The network runs at 16 kHz inside, so the DSP rate must be a
multiple of 16 kHz (48 kHz is). `wdsp.dll` grows from 5.6 to 12.4 MB (the two models).

NR value 5 is NNR: the NNR button in the NR row, DSP > NNR (RX1) and the RX2 menu's NNR, the old NR button's
cycle. Setup > DSP > AetherRX > NNR: Strength 0..100 (mask floor -10 dB at 0 to -50 dB at 100; 38 = WDSP's own -25 dB,
AetherSDR's default), Model Standard / Premium, and WDSP's tuning values (alpha, knee, tau, max gain, attack,
release; each starts at WDSP's own), Defaults button. A right click on the NNR button opens that tab. Saved in
`fork_nnr.txt`, the same for every receiver; the tuning values survive a DSP rate / buffer size change (WDSP
puts them back after rebuilding the networks).

Test hook: `THETIS_HIDPI_OPEN=nnrtest:14.340:USB:6.005:AM` tunes each frequency and logs, for NR off, NNR
Standard / Premium, strength 0 / 100, NR2 and off again, the mean post-AGC level (AGC_AV), AGC gain, S meter
and the process CPU over 3 s (the settings file is not written).

## NR4 as in AetherSDR, and the Final Output trim

NR4 runs on the libspecbleach AetherSDR vendors (`wdsp/libspecbleach`, compiled into wdsp.dll with MSVC in
C11 mode; patched for MSVC: two VLAs, `SB_WARN_UNUSED_RESULT`, the `_Static_assert` mapping only outside
C11), replacing the old prebuilt `specbleach.dll` (no longer linked; wdsp.dll now needs `libfftw3f-3.dll`,
which Thetis already ships). `sbnr.c` works as AetherSDR's SpecbleachFilter: 40 ms frames, parameters loaded
only when they change, after NR4 comes on (or Reset profile) the input passes through for 1 s while the
noise profile is learned. Two differences from AetherSDR:

- libspecbleach divides `suppression_strength` by 100 (it takes percent; its header says 0..1). AetherSDR
  passes 0..1, so its Suppression slider moves the over-subtraction by at most 1 %. Here the 0..1 control is
  sent as 0..100 %.
- A slow level normaliser around the library: libspecbleach works on absolute levels (silence below about
  -100 dB power, 0 dBFS = 96 dB SPL for its masking model) and AetherSDR feeds it audio after AGC; WDSP's
  samples before AGC are far quieter. The input is brought to a -20 dBFS mean square (1 s tracking) and
  the same per-sample gain, delayed by the library's latency, is taken off the output.

Setup > DSP > AetherRX > NR4 (AetherSDR's controls and defaults): noise estimation MMSE / Brandt / Martin,
Reset profile, Defaults, Adaptive noise estimation (on), Reduction 0..40 dB (10), Smoothing (0 %),
Whitening (0 %), Masking depth (0.50), Suppression (0.50). The same for RX1 and RX2 (`fork_nr4.txt`); they
replace the NR/ANF tab's NR4 RX1 / RX2 groups (hidden, a link in their place; their reduction / smoothing /
whitening handlers no longer set NR4). Brandt costs about twice the CPU of MMSE or Martin. With Adaptive off
nothing is learned, so nothing is reduced (as in AetherSDR). A right click on the NR4 button opens the page.

Final Output (Setup > DSP > AetherRX > Final Output): AetherSDR's RX trim as a slider, -12..+12 dB in 0.1 dB
steps, 0 dB button; it multiplies each receiver's output gain (WDSP panel gain, after the noise reductions,
AGC and filters, before the volume). Saved in `fork_output.txt`.

Test hook: `THETIS_HIDPI_OPEN=nr4test:14.340:USB` measures NR4 (suppression, masking, before and after
AGC), NNR and NR2 like `nnrtest`.

## Test settings (no rebuild needed)

Environment variables read when the first pan starts:

| Variable | Default | Meaning |
|---|---|---|
| `THETIS_RETUNE_LATENCY_MS` | 2.5 | time from sending a DDC frequency to its first sample at the DSP input |
| `THETIS_RETUNE_GUARD_MS` | 1.5 | muted time on each side of the audio switch |
| `THETIS_RETUNE_RAMP_MS` | 1.5 | fade time outside the muted part |

A wrong latency shows as a faint ghost of strong carriers while panning at full span, and as clicks.

## Building with Visual Studio 2022

The solution asks for the VS 2026 toolset (v145). With VS 2022:

```
MSBuild.exe "Project Files\Source\Thetis_VS2026.sln" -t:portaudio,cmASIO,wdsp,ChannelMaster,RawInput,Midi2Cat,Thetis ^
  -p:Configuration=Release -p:Platform=x64 -p:PlatformToolset=v143 -p:RestorePackagesConfig=true -restore -m
```

If the .NET Framework 4.8 Developer Pack is not installed, add
`-p:TargetFrameworkRootPath=<folder>\build` where `<folder>` is the unzipped NuGet package
`Microsoft.NETFramework.ReferenceAssemblies.net48`.

Output: `Project Files\bin\x64\Release\Thetis.exe`.

## Not done yet

- RX2: drag-to-pan is RX1 only (Thetis has one pan/zoom slider for RX1, RX2 and TX together; an RX1
  pan moves the RX2 view too, as the slider always did).
- The retune latency is a fixed estimate until measured on the radio.
- No Setup UI for these options yet.
- High DPI: checked on the main window, Setup (Hardware, Display, DSP AGC/ALC, Appearance General and
  Meters/Gadgets), CWX and Finder at 200 % with text size Default, +1 and +2; other dialogs, meter
  containers, RX2 and collapsed layouts not checked yet. Setup's Discover button still covers the start
  of the radio list header. System DPI aware: on a second monitor with
  a different scaling Windows stretches the window as before.
