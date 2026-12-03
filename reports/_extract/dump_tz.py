# -*- coding: utf-8 -*-
from docx import Document
from docx.oxml.ns import qn

def dump(path, out, limit=None):
    d = Document(path)
    sec = d.sections[0]
    lines = []
    lines.append(f"FILE {path}")
    lines.append(f"paras {len(d.paragraphs)} tables {len(d.tables)} sections {len(d.sections)}")
    lines.append(f"page {sec.page_width.mm:.1f}x{sec.page_height.mm:.1f}")
    lines.append(f"margins LRTB {sec.left_margin.mm:.2f} {sec.right_margin.mm:.2f} {sec.top_margin.mm:.2f} {sec.bottom_margin.mm:.2f}")
    lines.append("--- STYLES ---")
    styles = {}
    for p in d.paragraphs:
        styles[p.style.name] = styles.get(p.style.name, 0) + 1
    for k, v in sorted(styles.items(), key=lambda x: -x[1]):
        lines.append(f"{v:4} {k}")
    lines.append("--- TEXT ---")
    for i, p in enumerate(d.paragraphs):
        t = p.text.strip()
        if not t:
            continue
        name = p.style.name if p.style else ""
        al = str(p.alignment)
        ind = p.paragraph_format.first_line_indent
        ind_s = f"{ind.cm:.2f}" if ind else "-"
        bold = p.runs[0].bold if p.runs else None
        size = p.runs[0].font.size.pt if p.runs and p.runs[0].font.size else None
        pb = p.paragraph_format.page_break_before
        lines.append(f"[{i}|{name}|al={al}|ind={ind_s}|b={bold}|sz={size}|pb={pb}] {t}")
        if limit and i > limit:
            break
    lines.append("--- TABLES ---")
    for ti, table in enumerate(d.tables):
        lines.append(f"T{ti} {len(table.rows)}x{len(table.columns)}")
        for ri, row in enumerate(table.rows[:8]):
            cells = " | ".join(c.text.strip().replace("\n", " ")[:60] for c in row.cells)
            lines.append(f"  r{ri}: {cells}")
        if len(table.rows) > 8:
            lines.append(f"  ... {len(table.rows)-8} more rows")
    open(out, "w", encoding="utf-8").write("\n".join(lines))
    print(out, "chars", sum(len(x) for x in lines))

dump(r"C:\7semestr\DIPLOM\МолоковАМ\Техническое задание.docx",
     r"C:\7semestr\DIPLOM\GTM\reports\_extract\tz_molokov.txt")
dump(r"C:\7semestr\DIPLOM\inter\reports\Lab1_TZ_GTM.docx",
     r"C:\7semestr\DIPLOM\GTM\reports\_extract\tz_lab1.txt")
