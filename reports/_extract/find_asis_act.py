# -*- coding: utf-8 -*-
from docx import Document
import os
base = r"c:\7semestr\DIPLOM\GTM\reports"
for name in ["diplom1_правки.docx", "diplom1.docx", "diplom.docx"]:
    p = os.path.join(base, name)
    if not os.path.exists(p):
        continue
    d = Document(p)
    print(name, os.path.getmtime(p), "tables", len(d.tables))
    for i, para in enumerate(d.paragraphs):
        t = para.text.strip()
        if "деятельности" in t and ("AS-IS" in t or "1.2" in t or t.startswith("Рисунок 1.2") or t.startswith("Диаграмма деятельности")):
            print(f"  [{i}] {t[:160]}")
