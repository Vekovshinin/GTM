# -*- coding: utf-8 -*-
from docx import Document

d = Document(r"C:\7semestr\DIPLOM\GTM\reports\Курсовая_ГТМ.docx")
n = 0
for i, para in enumerate(d.paragraphs):
    xml = para._p.xml
    if 'w:type="page"' in xml or "w:pageBreakBefore" in xml:
        n += 1
        print(i, para.style.name, para.text[:60])
print("breaks", n)
for para in d.paragraphs:
    if para.text.startswith("Технология проектирования"):
        ind = para.paragraph_format.first_line_indent
        after = para.paragraph_format.space_after
        print("indent", ind.cm if ind else None, "after", after.pt if after else None, "align", para.alignment)
        break
