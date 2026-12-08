# -*- coding: utf-8 -*-
from docx import Document

d = Document(r"c:\7semestr\DIPLOM\GTM\reports\diplom1_правки.docx")
print("DIP paras", len(d.paragraphs), "tables", len(d.tables))
for p in d.paragraphs:
    t = p.text.strip()
    if t.startswith("Таблица") or t.startswith("1.4.") or t.startswith("1.1 ") or "Нефункциональные требования задают" in t or t.startswith("Требования относятся") or t.startswith("CSV формирует") or t.startswith("Актуализация данных"):
        print(t[:170])
print("--- NFT row ---")
# find nft by header
for table in d.tables:
    head = " | ".join(c.text.strip() for c in table.rows[0].cells)
    if head.startswith("Код") and "НФТ" not in head and len(table.rows) > 8 and "НФТ" in table.rows[1].cells[0].text:
        print("NFTCOLS", len(table.rows[0].cells), head)
        print("R6", [c.text[:80] for c in table.rows[6].cells])
        print("R7", [c.text[:90] for c in table.rows[7].cells])
print("--- TZ ---")
z = Document(r"c:\7semestr\DIPLOM\GTM\reports\ТЗ_GTM_чистовик_правки.docx")
print("TZ paras", len(z.paragraphs), "tables", len(z.tables))
for p in z.paragraphs:
    t = p.text.strip()
    if t.startswith("Выходные") or t.startswith("Лист") or t.startswith("Сводная") or t.startswith("Колонки") or t.startswith("CSV формирует"):
        print(t[:160])
