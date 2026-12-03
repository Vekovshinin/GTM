# -*- coding: utf-8 -*-
from docx import Document
p = r"C:\7semestr\DIPLOM\GTM\reports\ТЗ_GTM_исправлено.docx"
d = Document(p)
print("paras", len(d.paragraphs), "tables", len(d.tables))
n = sum(1 for x in d.paragraphs if x.text.strip().startswith("–"))
print("dashes", n)
print("--- title ---")
for i, para in enumerate(d.paragraphs[:25]):
    t = para.text.strip()
    if not t:
        print(i, "EMPTY", "before", para.paragraph_format.space_before)
        continue
    print(i, para.alignment, t[:80])
print("defs", any("Определения" in x.text for x in d.paragraphs))
print("3.4", any(x.text.startswith("3.4") for x in d.paragraphs))
