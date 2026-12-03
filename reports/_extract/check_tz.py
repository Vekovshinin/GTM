# -*- coding: utf-8 -*-
from docx import Document
from docx.oxml.ns import qn

p = r"C:\7semestr\DIPLOM\GTM\reports\ТЗ_GTM.docx"
d = Document(p)
s = d.sections[0]
print("margins", round(s.left_margin.mm, 1), round(s.right_margin.mm, 1), round(s.top_margin.mm, 1), round(s.bottom_margin.mm, 1))
print("paras", len(d.paragraphs), "tables", len(d.tables), "shd", len(list(d.element.iter(qn("w:shd")))))
text = "\n".join(x.text for x in d.paragraphs)
for bad in ["Desktop", "Mobile", "мобильн", "настольн", "три последних", ".NET 9", "Docker", "генератор CSV из закрытых"]:
    print(bad, bad.lower() in text.lower() or bad in text)
print("--- headings ---")
for para in d.paragraphs:
    if para.runs and para.runs[0].bold and para.text[:1].isdigit():
        print(para.text[:90])
print("--- captions ---")
for para in d.paragraphs:
    if para.text.startswith("Таблица"):
        print(para.text, para.alignment)
