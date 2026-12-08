# -*- coding: utf-8 -*-
from docx import Document

def dump(path, start_pred, n=25):
    d = Document(path)
    print("FILE", path)
    on = False
    left = 0
    for i, p in enumerate(d.paragraphs):
        t = p.text.strip()
        if start_pred(t):
            on = True
            left = n
        if on:
            print(f"[{i}] {t[:300]}")
            left -= 1
            if left <= 0:
                on = False
                print("---")

dump(r"c:\7semestr\DIPLOM\GTM\reports\diplom1.docx",
     lambda t: t.startswith("1.1 ") or t.startswith("1.3 Требования") or t.startswith("1.3.3") or t.startswith("1.4.1") or t.startswith("1.4.2") or t.startswith("1.4.3") or t.startswith("2.1 ") or t.startswith("2.2 "),
     8)

print("==== TZ input ====")
d = Document(r"c:\7semestr\DIPLOM\GTM\reports\ТЗ_GTM_чистовик.docx")
for i, p in enumerate(d.paragraphs):
    t = p.text.strip()
    if t.startswith("3.1") or t.startswith("3.4") or t.startswith("Таблица 1") or "CSV" in t[:80] or t.startswith("4.1.6"):
        print(f"[{i}] {t[:220]}")
