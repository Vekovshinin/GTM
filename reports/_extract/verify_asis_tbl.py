# -*- coding: utf-8 -*-
from docx import Document
d = Document(r"c:\7semestr\DIPLOM\GTM\reports\diplom1_правки_2.docx")
print("tables", len(d.tables))
for p in d.paragraphs:
    t = p.text.strip()
    if t.startswith("Таблица") or "Шаги этой диаграммы" in t or "1.6–" in t or "1.7–" in t:
        print(t[:180])
# first data row of the new table: find table whose header is Шаг and first cell of row1 is 1 and row count 11 and lane engineer first action
for table in d.tables:
    h = table.rows[0].cells[0].text.strip()
    if h == "Шаг" and "Собрать дебиты" in table.rows[1].cells[2].text:
        print("ASIS ROWS", len(table.rows) - 1)
        print(table.rows[5].cells[2].text[:80])
        break
