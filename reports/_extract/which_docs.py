# -*- coding: utf-8 -*-
from docx import Document
import os

files = [
    r"c:\7semestr\DIPLOM\GTM\reports\diplom.docx",
    r"c:\7semestr\DIPLOM\GTM\reports\diplom1.docx",
    r"c:\7semestr\DIPLOM\GTM\reports\ТЗ_GTM.docx",
    r"c:\7semestr\DIPLOM\GTM\reports\ТЗ_GTM_чистовик.docx",
]
for p in files:
    print("====", os.path.basename(p), os.path.getsize(p), os.path.getmtime(p))
    d = Document(p)
    print("paras", len(d.paragraphs), "tables", len(d.tables))
    for i, para in enumerate(d.paragraphs):
        t = para.text.strip()
        if not t:
            continue
        if t.startswith("1.") or t.startswith("2.") or t.startswith("3.") or t.startswith("4.") or "Нефункциональные" in t[:40] or t.startswith("Определения") or "входн" in t.lower()[:40]:
            if len(t) < 140:
                print(f"  [{i}] {t}")
