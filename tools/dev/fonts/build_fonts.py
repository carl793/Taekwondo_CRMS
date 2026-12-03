"""Builds the fonts the club app ships with (backend/UI/Fonts).

Both fonts are SIL Open Font License 1.1 with no Reserved Font Name, so Modified Versions may keep their names.

  * Bricolage Grotesque comes only as a variable font. Windows GDI (text boxes, tables, labels) needs static
    fonts, so this makes four fixed instances, each its own family so GDI can pick it by name:
        "Bricolage Grotesque"            400, optical size 14 (body text)
        "Bricolage Grotesque SemiBold"   600, optical size 14 (buttons, field captions)
        "Bricolage Grotesque ExtraBold"  800, optical size 14 (small labels, navigation)
        "Bricolage Grotesque Display"    800, optical size 32 (page titles, big numbers)
  * Atkinson Hyperlegible has no peso sign (U+20B1) or right arrow (U+2192), which the app prints.
    They are copied in from Bricolage Grotesque at the matching weight, scaled to Atkinson's cap height.

Sources (download into one folder first):
  https://raw.githubusercontent.com/google/fonts/main/ofl/bricolagegrotesque/BricolageGrotesque%5Bopsz,wdth,wght%5D.ttf
      saved as Bricolage-VF.ttf, plus OFL.txt saved as Bricolage-OFL.txt
  https://raw.githubusercontent.com/google/fonts/main/ofl/atkinsonhyperlegible/AtkinsonHyperlegible-Regular.ttf
  https://raw.githubusercontent.com/google/fonts/main/ofl/atkinsonhyperlegible/AtkinsonHyperlegible-Bold.ttf
      plus OFL.txt saved as Atkinson-OFL.txt

Usage: python -P build_fonts.py <source folder> <output folder>      (needs fontTools)
"""
import shutil
import sys
from pathlib import Path

from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

WINDOWS = (3, 1, 0x409)


def instance(vf_path, wght, opsz):
    vf = TTFont(vf_path)
    return instancer.instantiateVariableFont(vf, {"wght": wght, "opsz": opsz, "wdth": 100}, inplace=False, updateFontNames=False)


def rename(font, family, ps_name, weight, note):
    """One family per file with the style "Regular", so GDI and GDI+ find it by family name alone."""
    name = font["name"]
    version = name.getDebugName(5) or "Version 1.000"
    name.names = [n for n in name.names if n.platformID == 3 and n.nameID not in (1, 2, 3, 4, 6, 16, 17, 21, 22, 25)]
    for name_id, text in ((1, family), (2, "Regular"), (3, f"{version};{ps_name}"), (4, family), (6, ps_name)):
        name.setName(text, name_id, *WINDOWS)
    description = name.getDebugName(10) or ""
    name.setName((description + " " + note).strip(), 10, *WINDOWS)
    os2 = font["OS/2"]
    os2.usWeightClass = weight
    os2.fsSelection = (os2.fsSelection & ~0b1100001) | 0b1000000   # clear italic, bold, keep; set REGULAR
    font["head"].macStyle = 0


def copy_glyph(dst, src, codepoint, scale, new_name):
    src_cmap = src.getBestCmap()
    src_set = src.getGlyphSet()
    src_name = src_cmap[codepoint]
    pen = TTGlyphPen(None)
    src_set[src_name].draw(TransformPen(pen, (scale, 0, 0, scale, 0, 0)))
    glyph = pen.glyph()
    glyf = dst["glyf"]
    order = list(dst.getGlyphOrder())
    if new_name in order:
        raise SystemExit(f"{new_name} already exists in the target font")
    order.append(new_name)
    dst.setGlyphOrder(order)
    glyf.glyphOrder = order
    glyf[new_name] = glyph
    glyph.recalcBounds(glyf)
    advance = round(src_set[src_name].width * scale)
    dst["hmtx"][new_name] = (advance, getattr(glyph, "xMin", 0))
    for table in dst["cmap"].tables:
        if table.isUnicode():
            table.cmap[codepoint] = new_name


def main(source, output):
    source, output = Path(source), Path(output)
    output.mkdir(parents=True, exist_ok=True)
    vf = source / "Bricolage-VF.ttf"
    note = "Static instance made for the NTA Athlete CRMS (Windows GDI needs static fonts)."

    bricolage = [
        ("Bricolage Grotesque", "BricolageGrotesque-Text", 400, 14, "BricolageGrotesque-Text-Regular.ttf"),
        ("Bricolage Grotesque SemiBold", "BricolageGrotesque-TextSemiBold", 600, 14, "BricolageGrotesque-Text-SemiBold.ttf"),
        ("Bricolage Grotesque ExtraBold", "BricolageGrotesque-TextExtraBold", 800, 14, "BricolageGrotesque-Text-ExtraBold.ttf"),
        ("Bricolage Grotesque Display", "BricolageGrotesque-DisplayExtraBold", 800, 32, "BricolageGrotesque-Display-ExtraBold.ttf"),
    ]
    for family, ps_name, wght, opsz, file_name in bricolage:
        font = instance(vf, wght, opsz)
        # Windows builds GDI+ family names from STAT when it is present ("Bricolage Grotesque 14pt"),
        # which would hide the names set below. A static font has no axes left to describe.
        del font["STAT"]
        rename(font, family, ps_name, wght, note)
        font.save(output / file_name)
        print(f"{file_name}: {family}, wght {wght}, opsz {opsz}, {len(font.getGlyphOrder())} glyphs")

    for style, wght in (("Regular", 400), ("Bold", 700)):
        atk = TTFont(source / f"AtkinsonHyperlegible-{style}.ttf")
        # Per-glyph device tables would need entries for the new glyphs, and the digital signature no longer
        # matches a modified font (GDI+ then silently refuses every memory font added after it).
        for table in ("hdmx", "LTSH", "VDMX", "DSIG"):
            if table in atk:
                del atk[table]
        donor = instance(vf, wght, 14)
        scale = (atk["OS/2"].sCapHeight / donor["OS/2"].sCapHeight) * (atk["head"].unitsPerEm / donor["head"].unitsPerEm)
        copy_glyph(atk, donor, 0x20B1, scale, "peso")
        copy_glyph(atk, donor, 0x2192, scale, "arrowright")
        name = atk["name"]
        description = name.getDebugName(10) or ""
        name.setName((description + " Modified for the NTA Athlete CRMS: peso sign and right arrow added from Bricolage Grotesque.").strip(), 10, *WINDOWS)
        file_name = f"AtkinsonHyperlegible-{style}.ttf"
        atk.save(output / file_name)
        check = TTFont(output / file_name).getBestCmap()
        print(f"{file_name}: peso {0x20B1 in check}, arrow {0x2192 in check}, scale {scale:.3f}")

    shutil.copyfile(source / "Bricolage-OFL.txt", output / "OFL-BricolageGrotesque.txt")
    shutil.copyfile(source / "Atkinson-OFL.txt", output / "OFL-AtkinsonHyperlegible.txt")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
