# -*- coding: utf-8 -*-
from docx import Document
import os
import re

OUT = r"C:\7semestr\DIPLOM\GTM\reports\_extract"


def extract_around(path, keywords, window=3, max_hits=8):
    doc = Document(path)
    paras = [(i, (p.text or "").strip()) for i, p in enumerate(doc.paragraphs)]
    paras = [(i, t) for i, t in paras if t]
    hits = []
    for i, t in paras:
        low = t.lower()
        if any(k.lower() in low for k in keywords):
            hits.append(i)
    selected = set()
    idx_map = {i: t for i, t in paras}
    indices = [i for i, _ in paras]
    lines = [f"FILE: {os.path.basename(path)} keywords={keywords}"]
    count = 0
    for hi in hits:
        if count >= max_hits:
            break
        # find position in indices
        try:
            pos = indices.index(hi)
        except ValueError:
            continue
        start = max(0, pos - window)
        end = min(len(indices), pos + window + 1)
        block_ids = indices[start:end]
        key = tuple(block_ids)
        if key in selected:
            continue
        selected.add(key)
        count += 1
        lines.append(f"\n--- hit around para {hi} ---")
        for bi in block_ids:
            marker = ">>>" if bi == hi else "   "
            lines.append(f"{marker} [{bi}] {idx_map[bi][:500]}")
    return "\n".join(lines)


path_b = r"C:\7semestr\DIPLOM\БаяндинКС\РИС-22-1б-Баяндин-КС-ПЗ.docx"
path_m = r"C:\7semestr\DIPLOM\МолоковАМ\РИС-22-1б-Молоков-АМ-ПЗ.docx"

chunks = []
chunks.append(extract_around(path_b, ["TO-BE", "модель «TO-BE»", "модель “TO-BE”"], 2, 5))
chunks.append(extract_around(path_b, ["сравнительн", "сравнени", "Таблица"], 2, 6))
chunks.append(extract_around(path_b, ["нефункциональн", "Нефункциональн"], 2, 4))
chunks.append(extract_around(path_m, ["Выводы по разделу"], 5, 3))
chunks.append(extract_around(path_b, ["ВВЕДЕНИЕ"], 15, 1))

# dump table samples that look like comparison
for label, path in [("bayandin", path_b), ("molokov", path_m)]:
    doc = Document(path)
    lines = [f"\n=== TABLES sample {label} ==="]
    for ti, t in enumerate(doc.tables[:15]):
        first = " | ".join(c.text.strip().replace("\n", " ")[:40] for c in t.rows[0].cells)
        lines.append(f"T{ti} ({len(t.rows)}x{len(t.columns)}): {first}")
    chunks.append("\n".join(lines))

with open(os.path.join(OUT, "etalon_samples.txt"), "w", encoding="utf-8") as f:
    f.write("\n\n".join(chunks))
print("done")
