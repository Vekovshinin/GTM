# -*- coding: utf-8 -*-
from docx import Document

def dump(path, out, n=80):
    d = Document(path)
    lines = [f"FILE {path}", f"paras {len(d.paragraphs)} tables {len(d.tables)}"]
    for i, p in enumerate(d.paragraphs):
        t = p.text.strip()
        if not t:
            continue
        lines.append(f"[{i}|{p.style.name}] {t[:180]}")
        if i > n and "Анализ" not in path:
            break
    if "Анализ" in path:
        lines = [f"FILE {path}", f"paras {len(d.paragraphs)} tables {len(d.tables)}"]
        for i, p in enumerate(d.paragraphs):
            t = p.text.strip()
            if not t:
                continue
            if p.runs and p.runs[0].bold or t.startswith("Таблица") or t.startswith("Рисунок") or t[:2] in ("1 ", "1.") or t.startswith("1"):
                if len(t) < 160 or (p.runs and p.runs[0].bold):
                    lines.append(f"[{i}] {t[:160]}")
    open(out, "w", encoding="utf-8").write("\n".join(lines))
    print(out, len(lines))

dump(r"C:\7semestr\DIPLOM\GTM\reports\Задание чистовик1.docx",
     r"C:\7semestr\DIPLOM\GTM\reports\_extract\zad_head.txt", 200)
dump(r"C:\7semestr\DIPLOM\GTM\reports\Введение чистовик.docx",
     r"C:\7semestr\DIPLOM\GTM\reports\_extract\vved_head.txt", 80)
dump(r"C:\7semestr\DIPLOM\GTM\reports\АнализЧистовик.docx",
     r"C:\7semestr\DIPLOM\GTM\reports\_extract\an_head.txt", 400)
