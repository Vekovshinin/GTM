# -*- coding: utf-8 -*-
from docx import Document
d = Document(r"c:\7semestr\DIPLOM\GTM\reports\ТЗ_GTM_чистовик.docx")
for i in list(range(140, 155)) + list(range(205, 222)):
    t = d.paragraphs[i].text.strip().replace("\n", " ")
    print(f"[{i}] {t[:160]}")
