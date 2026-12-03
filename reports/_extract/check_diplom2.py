# -*- coding: utf-8 -*-
from docx import Document
p = r"C:\7semestr\DIPLOM\GTM\reports\diplom_исправлено.docx"
d = Document(p)
text = "\n".join(x.text for x in d.paragraphs)
for key in [
    "1.4.1 Формат входного набора",
    "1.4.2 Источник показателей",
    "1.4.3 Подготовка файлов",
    "Что такое входной файл",
    "формируются на основе файлов Petex",
    "лицензии Petex нет",
    "вертикальным дорожкам",
    "две: инженер-технолог и АС",
]:
    print(key, key in text)
print("blips", len(d.element.body.findall(".//{http://schemas.openxmlformats.org/drawingml/2006/main}blip")))
