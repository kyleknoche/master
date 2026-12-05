# Learning Reason 11: manual map and verified facts

Source: `C:\Projects\master\Reason_112_Operation_Manual.pdf` (1,420 pages, Reason 11.2). An identical copy (same MD5) is in `C:\Silverdale\Mouth\documentation\`, alongside the 11.3 Rack Plugin manual, the Europa manual and the MIDI chart. Kyle has Reason 11.3 installed.

## How to read it (for any Claude thread)
The device shell has `pdftotext`. Running `pdftotext -layout <pdf> ~/manual.txt` takes seconds. Split the output on form feeds (`\f`) to get pages, so the page number is the split index + 1. Read chapters on demand rather than all 1,420 pages.

## Chapter map (PDF page where each chapter starts)
| Ch | Topic | Page | Priority |
|---|---|---|---|
| 4 | Audio Basics (32-bit float engine, sample rates, buffer) | 73 | A |
| 5–7 | Sequencer, Recording, Arranging | 85, 133, 173 | B |
| 8 | Audio Editing (Bounce in Place, Bounce Clip to New Sample/REX) | 201 | A |
| 9–10 | Note/Automation editing, Blocks | 253, 309 | C |
| 11–12 | Rack, Players | 325, 341 | B |
| 14 | VST plugins | 377 | C |
| 15 | Sounds, Patches, Browser, Missing Sounds | 395 | A |
| 16 | Routing audio and CV | 425 | B |
| 17 | Main Mixer | 437 | A |
| 19 | Song File Handling (save, self-contain, MIDI export) | 515 | A, read |
| 20 | Importing and Exporting Audio (Export, Bounce Mixer Channels) | 527 | A, read |
| 21 | Sampling | 539 | B |
| 27–67 | Device chapters (Kong 627, Redrum 669, Europa 713, Grain 749, Thor 781, Subtractor 821, NN-XT 969, BV512 Vocoder 1129, Combinator 1269, ...) | | When a song uses that device |
| 68–69 | Menu reference, Key commands | 1341, 1393 | Lookup |

## Verified against Kyle's files (2026-12-04)
- **Bounce Mixer Channels → Audio Files on Disk** writes one file per mixer channel, named after the channel, into a sub-folder. The manual calls it `Bounced <song name>`, but every Silverdale folder is named `Bounce <song name>` (with `-1`, `-2` for repeats). Trust the files over the manual here.
- **Reason writes tempo into its exported WAVs.** All 93 WAVs in `Mouth\bounces` (22 folders) have a `JUNK` chunk that starts with `TEMPOMAP`. Its last u32 (big-endian) is the tempo × 1000, for example 90000 = 90 BPM. That's the same encoding as `SONGTEMPO` in the .reason file. There's also a `smpl` chunk. All 93 files are 16-bit stereo 44.1 kHz PCM.
  - Tempos: ALittleRespect 90, DEEP 69, DONT WANT YOU 126/70, Document 1 96, Dum Dum 87, nobookneeded 101, the way to go 123, most others 120.
  - Workbench.Bounce doesn't read this chunk yet. It's an easy, reliable tempo field, better than any audio-based BPM guess.
- **What's in the .reason file (ties to the X15 notes):** the song holds the rack, mixer and sequencer data, and recorded or imported audio, which is the float32 audio entries we decoded. Self-contained samples and REX files are also stored inside it, losslessly compressed to about 50%, so they're likely a different entry type from the raw float audio. That hasn't been seen in RealmSwitcher yet. **Save As** and **Save and Optimize** defragment the file.
- **Export MIDI File** writes a Type 1 SMF with one track per sequencer track, tempo and time signature. It's the readable route to note data, since REMB/BODY is packed.
- **Song Information** fields match the `WWWI` keys in the file: WINDOWTITLE, MORETEXT, WEBPAGE, EMAIL, plus a 256×256 JPG splash.

## Learning path for the A Little Respect cover
1. Open `sessions\ALittleRespect (erasure) - LATEST 2024-09-16.reason` and Save As a 2026 file (rule from the working-folder README).
2. Ch 17 Main Mixer and Ch 51 BV512 Vocoder: the stems include "Vocoder 1", so the vocal path runs through a vocoder (carrier = synth, modulator = voice).
3. Ch 20: re-bounce with "Song" range rather than "Loop". The 2024 stems are all 9.33 s, which is 14 beats at 90 BPM, so they look like a loop bounce.
4. File → Export MIDI File, so the note data is readable outside Reason.
