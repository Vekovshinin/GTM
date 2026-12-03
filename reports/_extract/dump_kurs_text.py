# -*- coding: utf-8 -*-
from docx import Document

d = Document(r"C:\Users\vekov\Downloads\Kursovaya_LinkChat.docx")
# first 90 non-empty
n = 0
for i, para in enumerate(d.paragraphs):
    t = para.text.strip()
    if not t:
        continue
    if i > 220:
        break
    if 60 < i < 104 or i < 70:
        print(f"[{i}] {t[:300]}")
        print("---")
