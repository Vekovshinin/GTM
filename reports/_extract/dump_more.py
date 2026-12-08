# -*- coding: utf-8 -*-
from docx import Document
d = Document(r"c:\7semestr\DIPLOM\GTM\reports\diplom1.docx")
for i in range(124, 134):
    print(i, d.paragraphs[i].text[:180].replace("\n"," "))
print("---16---")
for i in range(165, 176):
    print(i, d.paragraphs[i].text[:200].replace("\n"," "))
