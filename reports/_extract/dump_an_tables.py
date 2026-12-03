# -*- coding: utf-8 -*-
from docx import Document
d = Document(r"C:\7semestr\DIPLOM\GTM\reports\АнализЧистовик.docx")
lines = []
for ti, table in enumerate(d.tables):
    lines.append(f"===== T{ti} {len(table.rows)}x{len(table.columns)} =====")
    for ri, row in enumerate(table.rows):
        cells = [c.text.strip().replace("\n", " ") for c in row.cells]
        lines.append(" | ".join(cells))
open(r"C:\7semestr\DIPLOM\GTM\reports\_extract\an_tables.txt", "w", encoding="utf-8").write("\n".join(lines))
print("ok", len(d.tables))
