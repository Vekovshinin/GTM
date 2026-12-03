# -*- coding: utf-8 -*-
from docx import Document
d = Document(r"C:\7semestr\DIPLOM\GTM\reports\АнализЧистовик.docx")
lines = []
for i, p in enumerate(d.paragraphs):
    t = p.text.strip()
    if t:
        lines.append(t)
open(r"C:\7semestr\DIPLOM\GTM\reports\_extract\an_full.txt", "w", encoding="utf-8").write("\n\n".join(lines))
print(len(lines))
