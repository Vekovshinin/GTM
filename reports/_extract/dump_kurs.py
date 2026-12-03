# -*- coding: utf-8 -*-
from docx import Document
from docx.oxml.ns import qn

p = r"C:\Users\vekov\Downloads\Kursovaya_LinkChat.docx"
d = Document(p)
print("paragraphs", len(d.paragraphs), "tables", len(d.tables), "sections", len(d.sections))
sec = d.sections[0]
print("page", sec.page_width.mm, sec.page_height.mm)
print("margins LRTB", sec.left_margin.mm, sec.right_margin.mm, sec.top_margin.mm, sec.bottom_margin.mm)
print("--- STYLES used ---")
styles = {}
for i, para in enumerate(d.paragraphs):
    name = para.style.name if para.style is not None else ""
    styles[name] = styles.get(name, 0) + 1
for k, v in sorted(styles.items(), key=lambda x: -x[1]):
    print(f"{v:4} {k}")
print("--- OUTLINE ---")
for i, para in enumerate(d.paragraphs):
    t = para.text.strip()
    if not t:
        continue
    name = para.style.name if para.style else ""
    if name.startswith("Heading") or t.isupper() or t[:2] in ("1 ", "2 ", "3 ", "4 ", "5 ") or t.startswith("1.") or t.startswith("2.") or t.startswith("3.") or t.startswith("4.") or t.startswith("Рисунок") or t.startswith("Таблица") or t.startswith("ВВЕД") or t.startswith("ЗАКЛ") or t.startswith("СОДЕР") or t.startswith("РЕФЕР") or t.startswith("СПИСОК") or t.startswith("ПРИЛОЖ") or t.startswith("ОПРЕД") or t.startswith("Введен") or t.startswith("Заключ"):
        print(f"[{i}|{name}] {t[:160]}")
print("--- TABLES ---")
for ti, table in enumerate(d.tables):
    row0 = " | ".join(c.text.strip().replace("\n", " ")[:40] for c in table.rows[0].cells)
    print(f"T{ti} {len(table.rows)}x{len(table.columns)} {row0[:180]}")
print("--- IMAGES ---")
print("blips", len(d.element.body.findall(".//" + qn("a:blip"))))
