# -*- coding: utf-8 -*-
from docx import Document

p = r"c:\7semestr\DIPLOM\GTM\reports\diplom1_правки.docx"
d = Document(p)

def set_text(paragraph, text):
    runs = paragraph.runs
    runs[0].text = text
    for run in runs[1:]:
        run._r.getparent().remove(run._r)

n = 0
for para in d.paragraphs:
    t = para.text
    new = (t.replace("Таблица1.", "Таблица 1.")
             .replace("таблице1.", "таблице 1.")
             .replace("таблицы1.", "таблицы 1."))
    if new != t:
        set_text(para, new)
        n += 1
d.save(p)
print("fixed", n)
