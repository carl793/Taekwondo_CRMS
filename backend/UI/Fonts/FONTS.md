# Fonts in the club app

Both typefaces are licensed under the SIL Open Font License 1.1 (the licence texts are in this folder and are copied next to the app when it is built). Neither licence declares a Reserved Font Name, so the modified versions below keep their names.

| File | Family name in the app | What it is |
|---|---|---|
| BricolageGrotesque-Text-Regular.ttf | Bricolage Grotesque | weight 400, optical size 14 |
| BricolageGrotesque-Text-SemiBold.ttf | Bricolage Grotesque SemiBold | weight 600, optical size 14 |
| BricolageGrotesque-Text-ExtraBold.ttf | Bricolage Grotesque ExtraBold | weight 800, optical size 14 |
| BricolageGrotesque-Display-ExtraBold.ttf | Bricolage Grotesque Display | weight 800, optical size 32 |
| AtkinsonHyperlegible-Regular.ttf | Atkinson Hyperlegible | regular |
| AtkinsonHyperlegible-Bold.ttf | Atkinson Hyperlegible | bold |

## Sources

- Bricolage Grotesque, Copyright 2022 The Bricolage Grotesque Project Authors (https://github.com/ateliertriay/bricolage), from google/fonts `ofl/bricolagegrotesque` (variable font).
- Atkinson Hyperlegible, Copyright 2020 Braille Institute of America, Inc., from google/fonts `ofl/atkinsonhyperlegible`.

## Changes (made by `tools/dev/fonts/build_fonts.py`)

- Bricolage Grotesque: Windows' text drawing for text boxes and tables (GDI) needs fixed fonts, so the variable font was turned into the four fixed instances above. Each one is its own family so it can be picked by name. Their STAT tables were removed (Windows otherwise names them "Bricolage Grotesque 14pt").
- Atkinson Hyperlegible: the peso sign (U+20B1) and the right arrow (U+2192), which the app prints, were copied in from Bricolage Grotesque at the matching weight, scaled to Atkinson's cap height. Device-metrics tables and the digital signature were dropped because they no longer matched.

The app loads the fonts from inside itself for its own use only (UI/Theme/SkinFonts.cs); nothing is installed on the PC.
