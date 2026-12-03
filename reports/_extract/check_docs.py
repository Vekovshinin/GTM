# -*- coding: utf-8 -*-
from docx import Document
from docx.oxml.ns import qn

for path in (
    r"C:\7semestr\DIPLOM\GTM\reports\Предметная область.docx",
    r"C:\7semestr\DIPLOM\GTM\reports\Код.docx",
):
    d = Document(path)
    caps = [p.text for p in d.paragraphs if p.text.startswith("Таблица")]
    heads = [p.text for p in d.paragraphs if p.runs and p.runs[0].bold and p.runs[0].font.size and p.runs[0].font.size.pt >= 14]
    print(path.split("\\")[-1], "tables", len(d.tables), "captions", len(caps), "shd", len(list(d.element.iter(qn("w:shd")))))
    print(" heads:", " | ".join(heads[:8]), "...")
    if "Предмет" in path:
        print(" last captions:", caps[-3:])
