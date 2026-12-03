# -*- coding: utf-8 -*-
from docx import Document

def dump(path, out):
    d = Document(path)
    paras = [(i, (p.text or "").strip(), p.style.name if p.style else "") for i, p in enumerate(d.paragraphs)]
    paras = [(i, t, s) for i, t, s in paras if t]
    lines = []
    # find last substantial VVEDENIE before section 1
    starts = [n for n, (i, t, s) in enumerate(paras) if t.upper() == "ВВЕДЕНИЕ"]
    lines.append(f"starts {starts}")
    if not starts:
        return
    # take the start whose following paragraph is long
    chosen = starts[-1]
    for n in starts:
        nxt = paras[n + 1][1] if n + 1 < len(paras) else ""
        if len(nxt) > 200:
            chosen = n
            break
    lines.append(f"chosen {chosen} para {paras[chosen][0]}")
    for n in range(chosen, min(chosen + 25, len(paras))):
        i, t, s = paras[n]
        if t.startswith("1 ") or t.startswith("1.") or t.startswith("1\t"):
            break
        lines.append(f"[{s}] {t}")
    with open(out, "w", encoding="utf-8") as f:
        f.write("\n\n".join(lines))
    print(out, "ok")

dump(
    r"C:\7semestr\DIPLOM\БаяндинКС\РИС-22-1б-Баяндин-КС-ПЗ.docx",
    r"C:\7semestr\DIPLOM\GTM\reports\_extract\intro_bayandin.txt",
)
dump(
    r"C:\7semestr\DIPLOM\МолоковАМ\РИС-22-1б-Молоков-АМ-ПЗ.docx",
    r"C:\7semestr\DIPLOM\GTM\reports\_extract\intro_molokov.txt",
)
