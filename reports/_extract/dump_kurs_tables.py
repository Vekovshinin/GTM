# -*- coding: utf-8 -*-
from docx import Document

d = Document(r"C:\Users\vekov\Downloads\Kursovaya_LinkChat.docx")
for ti in (0, 1, 2, 3, 4, 5):
    print("==== TABLE", ti)
    for row in d.tables[ti].rows:
        cells = [c.text.strip().replace("\n", " ") for c in row.cells]
        # unique consecutive
        out = []
        for c in cells:
            if not out or out[-1] != c:
                out.append(c)
        print(" | ".join(out)[:220])
print("==== LIT")
for para in d.paragraphs:
    t = para.text.strip()
    if t[:2].isdigit() and t[1] == "." or (len(t) > 2 and t[0].isdigit() and t[1] == "."):
        if "Соммервилл" in t or t.startswith("1.") or t.startswith("2.") or t.startswith("3.") or t.startswith("4.") or t.startswith("5.") or t.startswith("6.") or t.startswith("7.") or t.startswith("8.") or t.startswith("9.") or t.startswith("10.") or t.startswith("11.") or t.startswith("12."):
            print(t[:220])
