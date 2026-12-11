# Product video (60 s ad)

Made 2026-12-06 from the real app, no mock-ups.

1. Footage: build the app into `tools/dev/ui-probe/out/desk` (Release) and the probe (Debug), then
   `NTA_TEST_SERVER=(localdb)\MSSQLLocalDB NTA_UI_ONLY=lab2 NTA_UI_REEL=<folder> tools/dev/ui-probe/bin/Debug/net10.0-windows/UiProbe2.exe`
   (about 12 minutes: a Premium club "Katma Taekwondo Club" with a year of demo data, driven off-screen; pictures + reel.json).
2. Music: `python music.py music.wav` (synthesised, 120 BPM, every chapter change on a bar line).
3. Video: `python compose.py <footage folder> music.wav out.mp4` (needs Pillow, numpy and imageio-ffmpeg; about 10 minutes).
   `--still 9.5,16.9` renders single frames to check; `--preview 300` encodes the first 10 seconds.

Story: intro, title, six chapters coloured like the belt ranks (white: leads/trials/emails, yellow: enrollment,
green: attendance, blue: promotion tests and tournaments, red: retention and email review, black: catalogs, reports,
branches), dark mode, cloud backup and the three plans, end card.
