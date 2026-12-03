# -*- coding: utf-8 -*-
from docx import Document
from docx.oxml.ns import qn
p = r"C:\7semestr\DIPLOM\GTM\reports\diplom.docx"
d = Document(p)
print("paras", len(d.paragraphs), "tables", len(d.tables), "blips", len(d.element.body.findall(".//{http://schemas.openxmlformats.org/drawingml/2006/main}blip")))
print("shd", len(list(d.element.iter(qn("w:shd")))))
text = "\n".join(x.text for x in d.paragraphs)
for key in ["ВВЕДЕНИЕ", "1 Анализ", "1.4.3 Кто готовит CSV", "2 Проектирование", "Рисунок 1.1", "Рисунок 1.2", "Рисунок 2.1", "Рисунок 2.2", "З А Д А Н И Е", "Вековшинин"]:
    print(key, key in text)
print("--- bold heads ---")
for para in d.paragraphs:
    t = para.text.strip()
    if t.startswith("1.") or t.startswith("2.") or t in ("ВВЕДЕНИЕ", "1 Анализ предметной области", "2 Проектирование"):
        if para.runs and para.runs[0].bold:
            print(t[:90])
