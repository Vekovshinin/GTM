# -*- coding: utf-8 -*-
from docx import Document
d = Document(r"C:\7semestr\DIPLOM\GTM\reports\Конструкторский разделЧистовик.docx")
print("paras", len(d.paragraphs), "tables", len(d.tables), "blips", len(d.element.body.findall(".//{http://schemas.openxmlformats.org/drawingml/2006/main}blip")))
for i, p in enumerate(d.paragraphs):
    t = p.text.strip()
    if not t:
        continue
    if (p.runs and p.runs[0].bold) or t.startswith("Рисунок") or t.startswith("Таблица") or t.startswith("2"):
        print(f"[{i}] {t[:150]}")
