# -*- coding: utf-8 -*-
from docx import Document
import os
import re

OUT = r"C:\7semestr\DIPLOM\GTM\reports\_extract"
os.makedirs(OUT, exist_ok=True)


def heading_level(style_name):
    if not style_name:
        return None
    s = style_name.lower()
    m = re.search(r"heading\s*(\d+)", s)
    if m:
        return int(m.group(1))
    m = re.search(r"заголовок\s*(\d+)", s)
    if m:
        return int(m.group(1))
    if "title" in s or "название" in s:
        return 0
    return None


def dump_full(path, out_name):
    doc = Document(path)
    lines = []
    lines.append(f"FILE: {path}")
    lines.append(f"paragraphs={len(doc.paragraphs)} tables={len(doc.tables)}")
    lines.append("---")
    for i, p in enumerate(doc.paragraphs):
        text = (p.text or "").strip()
        if not text:
            continue
        style = p.style.name if p.style else ""
        lines.append(f"[{i}|{style}] {text}")
    for ti, t in enumerate(doc.tables):
        lines.append(f"\n=== TABLE {ti} ({len(t.rows)}x{len(t.columns)}) ===")
        for ri, row in enumerate(t.rows[:60]):
            cells = [c.text.strip().replace("\n", " ") for c in row.cells]
            lines.append(" | ".join(cells))
        if len(t.rows) > 60:
            lines.append(f"... ({len(t.rows) - 60} more rows)")
    out_path = os.path.join(OUT, out_name)
    with open(out_path, "w", encoding="utf-8") as f:
        f.write("\n".join(lines))
    print("wrote", out_path, "lines", len(lines))


def dump_headings(path, out_name):
    doc = Document(path)
    lines = []
    lines.append(f"FILE: {os.path.basename(path)}")
    lines.append(f"paragraphs={len(doc.paragraphs)} tables={len(doc.tables)}")
    lines.append("--- HEADINGS ---")
    headings = []
    for i, p in enumerate(doc.paragraphs):
        text = (p.text or "").strip()
        if not text:
            continue
        style = p.style.name if p.style else ""
        lvl = heading_level(style)
        is_heading = False
        if lvl is not None:
            is_heading = True
        elif re.match(
            r"^(ВВЕДЕНИЕ|ЗАКЛЮЧЕНИЕ|СПИСОК|ПРИЛОЖЕНИЕ|СОДЕРЖАНИЕ|РЕФЕРАТ|АННОТАЦИЯ|СПИСОК ИСПОЛЬЗОВАННЫХ|СПИСОК СОКРАЩЕНИЙ)",
            text,
            re.I,
        ):
            is_heading = True
            lvl = 1
        elif re.match(r"^\d+(\.\d+)*\.?\s+\S", text) and len(text) < 200:
            is_heading = True
            first = text.split()[0].rstrip(".")
            lvl = min(4, first.count(".") + 1)
        if is_heading:
            indent = "  " * max(0, (lvl or 1) - 1)
            line = f"{indent}[{style}|L{lvl}] {text[:250]}"
            lines.append(line)
            headings.append(text[:250])
    # also capture first ~80 nonempty paras for front matter
    lines.append("\n--- FRONT MATTER (first 100 nonempty) ---")
    count = 0
    for i, p in enumerate(doc.paragraphs):
        text = (p.text or "").strip()
        if not text:
            continue
        style = p.style.name if p.style else ""
        lines.append(f"[{i}|{style}] {text[:400]}")
        count += 1
        if count >= 100:
            break
    out_path = os.path.join(OUT, out_name)
    with open(out_path, "w", encoding="utf-8") as f:
        f.write("\n".join(lines))
    print("wrote", out_path, "headings", len(headings))


# User reports - full text
for name in ["Анализ.docx", "ВВЕДЕНИЕ.docx", "диплом.docx", "Задание чистовик1.docx"]:
    dump_full(
        os.path.join(r"C:\7semestr\DIPLOM\GTM\reports", name),
        name.replace(".docx", ".txt"),
    )

# Reference diplomas - headings + front matter
dump_headings(
    r"C:\7semestr\DIPLOM\БаяндинКС\РИС-22-1б-Баяндин-КС-ПЗ.docx",
    "etalon_bayandin_toc.txt",
)
dump_headings(
    r"C:\7semestr\DIPLOM\МолоковАМ\РИС-22-1б-Молоков-АМ-ПЗ.docx",
    "etalon_molokov_toc.txt",
)
