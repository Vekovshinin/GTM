# -*- coding: utf-8 -*-
from docx import Document
d = Document(r"c:\7semestr\DIPLOM\GTM\reports\diplom1.docx")
print("style0", d.tables[4].style.name if d.tables[4].style else None)
print("---T1.2---")
for row in d.tables[5].rows:
    print(" | ".join(c.text.strip().replace("\n"," ")[:80] for c in row.cells))
print("---T1.3---")
for row in d.tables[6].rows:
    print(" | ".join(c.text.strip().replace("\n"," ")[:90] for c in row.cells))
print("---T1.4---")
for row in d.tables[7].rows:
    print(" | ".join(c.text.strip().replace("\n"," ")[:100] for c in row.cells))
print("p134", d.paragraphs[134].text)
print("p142", d.paragraphs[142].text)
