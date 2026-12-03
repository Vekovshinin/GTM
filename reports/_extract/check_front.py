# -*- coding: utf-8 -*-
from docx import Document

d = Document(r"C:\7semestr\DIPLOM\GTM\reports\Курсовая_ГТМ.docx")
for i, para in enumerate(d.paragraphs):
    if 45 <= i <= 115:
        mark = ""
        if 'w:type="page"' in para._p.xml:
            mark = " [PAGE]"
        t = para.text.strip()
        if t or mark:
            print(f"{i}{mark} {t[:70]}")
