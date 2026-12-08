# -*- coding: utf-8 -*-
from docx import Document
d = Document(r"c:\7semestr\DIPLOM\GTM\reports\diplom1_правки.docx")
for p in d.paragraphs:
    t = p.text.strip()
    if t.startswith("Таблица") or t.startswith("ID —") or t.startswith("Date —") or t.startswith("PlastID —") or t.startswith("В заголовке") or "таблиц 1." in t or t.startswith("Требования относятся") or t.startswith("Нефункциональные требования задают условия"):
        print(t[:200])
        print("---")
