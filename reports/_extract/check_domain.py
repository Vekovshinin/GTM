# -*- coding: utf-8 -*-
from docx import Document
from docx.oxml.ns import qn

d = Document(r"C:\7semestr\DIPLOM\GTM\reports\Предметная область.docx")
print("paras", len(d.paragraphs), "tables", len(d.tables))
print("shd", len(list(d.element.iter(qn("w:shd")))))
for p in d.paragraphs:
    if p.runs and p.runs[0].bold and p.runs[0].font.size and p.runs[0].font.size.pt >= 14 and len(p.text) < 80:
        print("-", p.text)
print("--- captions ---")
for p in d.paragraphs:
    if p.text.startswith("Таблица"):
        print(p.text[:80])
