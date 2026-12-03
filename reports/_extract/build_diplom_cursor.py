# -*- coding: utf-8 -*-
"""Чистовик: титул, задание, график, введение, анализ предметной области."""
import os
from PIL import Image, ImageDraw, ImageFont
from docx import Document
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_LINE_SPACING
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Mm, Pt, RGBColor, Emu

OUT = r"C:\7semestr\DIPLOM\GTM\reports\ДипломКурсор.docx"
FIG = r"C:\7semestr\DIPLOM\GTM\reports\_extract"
FONT_PATH = r"C:\Windows\Fonts\times.ttf"

GOAL = (
    "автоматизация процесса построения геолого-технологических моделей "
    "нефтегазовых месторождений на основе загружаемых исторических данных "
    "с последующим ретроспективным анализом, выявлением аномалий и "
    "прогнозированием показателей работы скважин и пластов"
)
OBJ = (
    "процессы анализа фактических данных и прогнозирования показателей "
    "работы скважин на нефтегазодобывающем предприятии"
)
SUBJ = (
    "методы и средства автоматизации загрузки промысловых данных, "
    "ретроспективного расчёта, выявления аномалий и прогнозирования "
    "показателей эксплуатации нефтегазового месторождения"
)
RESULT = (
    "спроектированная, разработанная и протестированная автоматизированная "
    "система построения геолого-технологических моделей, обеспечивающая "
    "загрузку исторических данных в формате CSV, визуализацию объектов, "
    "ретроспективный анализ с выявлением аномалий, прогнозирование "
    "показателей скважин и пластов и формирование отчёта"
)
TASKS = [
    "изучить существующий процесс анализа данных и прогнозирования показателей работы скважин на нефтегазодобывающем предприятии и выявить его недостатки;",
    "проанализировать существующие решения для ретроспективного анализа, визуализации и прогнозного расчёта показателей месторождения;",
    "разработать техническое задание по ГОСТ 34.602–2020;",
    "разработать модель «AS-IS», сформулировать бизнес-требования, разработать модель «TO-BE» и функциональные требования к системе;",
    "спроектировать архитектуру системы, структуру базы данных и пользовательский интерфейс;",
    "разработать и реализовать загрузку данных месторождения из файлов CSV и их сохранение в базе данных;",
    "разработать и реализовать алгоритм ретроспективного расчёта показателей и выявления аномалий за выбранный период;",
    "разработать и реализовать алгоритмы прогнозирования показателей на основе фактических данных с оценкой погрешности;",
    "разработать ретроспективный и прогнозный отчёт с визуализацией динамики показателей;",
    "провести тестирование разработанной системы;",
    "выполнить технико-экономическую оценку эффективности разработки;",
    "проанализировать требования к защите информации, определить класс защищённости и применяемые меры защиты программного обеспечения.",
]
SOURCES = [
    "Прайс, М. C# 13 и .NET 9. Современная кросс-платформенная разработка / М. Прайс ; пер. с англ. — 9-е изд. — Санкт-Петербург : Питер, 2025. — 848 с.",
    "Моргунов, Е. П. PostgreSQL. Основы языка SQL : учебное пособие / Е. П. Моргунов. — Санкт-Петербург : БХВ-Петербург, 2025. — 335 с.",
    "Смит, Дж. Entity Framework Core в действии / Дж. Смит ; пер. с англ. — Москва : ДМК Пресс, 2022. — 520 с.",
    "Документация ASP.NET Core [Электронный ресурс]. — URL: https://learn.microsoft.com/aspnet/core/ (дата обращения: 09.11.2026).",
    "Афанасьев, В. Н. Анализ временных рядов и прогнозирование : учебник / В. Н. Афанасьев, М. М. Юзбашев. — 2-е изд., перераб. и доп. — Москва : Финансы и статистика, 2021. — 320 с.",
    "Дуброва, Т. А. Статистические методы прогнозирования : учебное пособие / Т. А. Дуброва. — Москва : ЮНИТИ-ДАНА, 2022. — 207 с.",
    "ГОСТ 34.602–2020. Информационная технология. Комплекс стандартов на автоматизированные системы. Техническое задание на создание автоматизированной системы.",
    "Arps, J. J. Analysis of Decline Curves // Transactions of the AIME. — 1945. — Vol. 160. — P. 228–247.",
    "Leaflet. An open-source JavaScript library for mobile-friendly interactive maps [Электронный ресурс]. — URL: https://leafletjs.com/ (дата обращения: 09.11.2026).",
    "Chart.js. Open source HTML5 charts [Электронный ресурс]. — URL: https://www.chartjs.org/ (дата обращения: 09.11.2026).",
]


def font(size):
    return ImageFont.truetype(FONT_PATH, size)


def wrap(draw, text, fnt, max_w):
    lines = []
    for paragraph in text.split("\n"):
        words = paragraph.split()
        cur = ""
        for word in words:
            trial = word if not cur else cur + " " + word
            if draw.textlength(trial, font=fnt) <= max_w:
                cur = trial
            else:
                if cur:
                    lines.append(cur)
                cur = word
        lines.append(cur)
    return lines


def draw_center(draw, text, box, fnt, fill="black"):
    x0, y0, x1, y1 = box
    lines = wrap(draw, text, fnt, x1 - x0 - 16)
    heights = []
    for line in lines:
        bbox = draw.textbbox((0, 0), line, font=fnt)
        heights.append(bbox[3] - bbox[1])
    gap = 4
    total = sum(heights) + gap * (len(lines) - 1)
    y = y0 + (y1 - y0 - total) / 2
    for line, h in zip(lines, heights):
        w = draw.textlength(line, font=fnt)
        draw.text(((x0 + x1 - w) / 2, y), line, font=fnt, fill=fill)
        y += h + gap


def make_asis(path):
    w, h = 1100, 1280
    img = Image.new("RGB", (w, h), "white")
    d = ImageDraw.Draw(img)
    fnt = font(28)
    steps = [
        "1. Сбор данных из учётных систем\nи ручная подготовка файлов",
        "2. Загрузка в симулятор\nи физический расчёт",
        "3. Ручная адаптация модели\nпод историю разработки",
        "4. Выгрузка в электронные таблицы\nи сопоставление «факт / расчёт»",
        "5. Визуальный поиск аномалий\nи отдельный прогнозный сценарий",
        "6. Сборка отчёта",
    ]
    bw, bh, gap = 760, 130, 68
    x = (w - bw) // 2
    y = 36
    for i, text in enumerate(steps):
        d.rounded_rectangle([x, y, x + bw, y + bh], radius=10, outline="black", width=3)
        draw_center(d, text, (x, y, x + bw, y + bh), fnt)
        if i < len(steps) - 1:
            ax = w // 2
            y1 = y + bh
            y2 = y + bh + gap
            d.line([(ax, y1), (ax, y2 - 16)], fill="black", width=3)
            d.polygon([(ax - 12, y2 - 18), (ax + 12, y2 - 18), (ax, y2)], fill="black")
        y += bh + gap
    img.save(path, dpi=(150, 150))


def make_usecase(path):
    w, h = 1500, 1480
    img = Image.new("RGB", (w, h), "white")
    d = ImageDraw.Draw(img)
    title_f = font(30)
    label_f = font(28)
    actor_f = font(28)
    d.rectangle([560, 24, 1460, 1450], outline="black", width=3)
    title = "Автоматизированная система построения ГТМ"
    tw = d.textlength(title, font=title_f)
    d.text(((560 + 1460 - tw) / 2, 48), title, font=title_f, fill="black")
    ax, ay = 230, 740
    d.ellipse([ax - 32, ay - 168, ax + 32, ay - 104], outline="black", width=3)
    d.line([(ax, ay - 104), (ax, ay + 16)], fill="black", width=3)
    d.line([(ax - 62, ay - 46), (ax + 62, ay - 46)], fill="black", width=3)
    d.line([(ax, ay + 16), (ax - 52, ay + 100)], fill="black", width=3)
    d.line([(ax, ay + 16), (ax + 52, ay + 100)], fill="black", width=3)
    name = "Инженер"
    nw = d.textlength(name, font=actor_f)
    d.text((ax - nw / 2, ay + 118), name, font=actor_f, fill="black")
    cases = [
        "Войти в систему",
        "Загрузить модель",
        "Проверить качество данных",
        "Показать объекты на карте",
        "Выполнить ретроспективу",
        "Построить прогноз",
        "Сформировать отчёт",
        "Вести мероприятия ГТМ",
    ]
    for i, text in enumerate(cases):
        cx, cy = 1010, 170 + i * 155
        d.ellipse([cx - 250, cy - 48, cx + 250, cy + 48], outline="black", width=3)
        draw_center(d, text, (cx - 230, cy - 40, cx + 230, cy + 40), label_f)
        d.line([(ax + 70, ay - 30), (cx - 250, cy)], fill="black", width=2)
    img.save(path, dpi=(150, 150))


def set_run_font(run, size=14, bold=False, italic=False):
    run.font.name = "Times New Roman"
    run.font.size = Pt(size)
    run.bold = bold
    run.italic = italic
    run.font.color.rgb = RGBColor(0, 0, 0)
    rPr = run._element.get_or_add_rPr()
    rFonts = rPr.find(qn("w:rFonts"))
    if rFonts is None:
        rFonts = OxmlElement("w:rFonts")
        rPr.append(rFonts)
    for attr in ("w:ascii", "w:hAnsi", "w:cs", "w:eastAsia"):
        rFonts.set(qn(attr), "Times New Roman")


def set_paragraph_format(p, align="justify", indent=True, before=0, after=0, line=1.5, center=False):
    pf = p.paragraph_format
    pf.space_before = Pt(before)
    pf.space_after = Pt(after)
    pf.line_spacing = line
    pf.line_spacing_rule = WD_LINE_SPACING.MULTIPLE
    if center or align == "center":
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        pf.first_line_indent = Cm(0)
    elif align == "left":
        p.alignment = WD_ALIGN_PARAGRAPH.LEFT
        pf.first_line_indent = Cm(1.25) if indent else Cm(0)
    elif align == "right":
        p.alignment = WD_ALIGN_PARAGRAPH.RIGHT
        pf.first_line_indent = Cm(0)
    else:
        p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
        pf.first_line_indent = Cm(1.25) if indent else Cm(0)


def add_text(doc, text, align="justify", indent=True, size=14, bold=False, italic=False, before=0, after=0, center=False):
    p = doc.add_paragraph()
    set_paragraph_format(p, align=align, indent=indent, before=before, after=after, center=center)
    run = p.add_run(text)
    set_run_font(run, size=size, bold=bold, italic=italic)
    return p


def add_mixed(doc, parts, align="justify", indent=True, before=0, after=0, size=14):
    p = doc.add_paragraph()
    set_paragraph_format(p, align=align, indent=indent, before=before, after=after)
    for text, bold, italic in parts:
        run = p.add_run(text)
        set_run_font(run, size=size, bold=bold, italic=italic)
    return p


def shade(cell, color):
    tc = cell._tc
    tcPr = tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:fill"), color)
    shd.set(qn("w:val"), "clear")
    tcPr.append(shd)


def set_cell_border(cell):
    tc = cell._tc
    tcPr = tc.get_or_add_tcPr()
    tcBorders = OxmlElement("w:tcBorders")
    for edge in ("top", "left", "bottom", "right"):
        el = OxmlElement(f"w:{edge}")
        el.set(qn("w:val"), "single")
        el.set(qn("w:sz"), "4")
        el.set(qn("w:space"), "0")
        el.set(qn("w:color"), "000000")
        tcBorders.append(el)
    tcPr.append(tcBorders)


def set_cell_text(cell, text, size=10, bold=False, align="center"):
    cell.text = ""
    p = cell.paragraphs[0]
    p.alignment = {
        "center": WD_ALIGN_PARAGRAPH.CENTER,
        "left": WD_ALIGN_PARAGRAPH.LEFT,
        "justify": WD_ALIGN_PARAGRAPH.JUSTIFY,
    }[align]
    p.paragraph_format.space_before = Pt(2)
    p.paragraph_format.space_after = Pt(2)
    p.paragraph_format.line_spacing = 1.0
    p.paragraph_format.first_line_indent = Cm(0)
    run = p.add_run(text)
    set_run_font(run, size=size, bold=bold)
    tc = cell._tc
    tcPr = tc.get_or_add_tcPr()
    vAlign = OxmlElement("w:vAlign")
    vAlign.set(qn("w:val"), "center")
    tcPr.append(vAlign)


def prevent_row_split(row):
    tr = row._tr
    trPr = tr.get_or_add_trPr()
    cant = OxmlElement("w:cantSplit")
    trPr.append(cant)


def mark_header(row):
    tr = row._tr
    trPr = tr.get_or_add_trPr()
    hdr = OxmlElement("w:tblHeader")
    hdr.set(qn("w:val"), "true")
    trPr.append(hdr)


def set_widths(table, widths):
    table.autofit = False
    table.allow_autofit = False
    tbl = table._tbl
    tblPr = tbl.tblPr
    tblW = tblPr.find(qn("w:tblW"))
    if tblW is None:
        tblW = OxmlElement("w:tblW")
        tblPr.append(tblW)
    total = int(sum(widths) * 567)
    tblW.set(qn("w:w"), str(total))
    tblW.set(qn("w:type"), "dxa")
    grid = tbl.find(qn("w:tblGrid"))
    if grid is not None:
        for child in list(grid):
            grid.remove(child)
    else:
        grid = OxmlElement("w:tblGrid")
        tblPr.addnext(grid)
    for w in widths:
        gc = OxmlElement("w:gridCol")
        gc.set(qn("w:w"), str(int(w * 567)))
        grid.append(gc)
    for row in table.rows:
        for i, cell in enumerate(row.cells):
            cell.width = Cm(widths[i])
            tc = cell._tc
            tcPr = tc.get_or_add_tcPr()
            tcW = tcPr.find(qn("w:tcW"))
            if tcW is None:
                tcW = OxmlElement("w:tcW")
                tcPr.append(tcW)
            tcW.set(qn("w:w"), str(int(widths[i] * 567)))
            tcW.set(qn("w:type"), "dxa")


def add_caption(doc, text):
    return add_text(doc, text, align="center", indent=False, size=14, before=12, after=6)


def add_table(doc, headers, rows, widths, header=True, font_size=10, body_align="center"):
    table = doc.add_table(rows=1 + len(rows), cols=len(headers))
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.style = "Table Grid"
    for i, head in enumerate(headers):
        cell = table.rows[0].cells[i]
        set_cell_text(cell, head, size=font_size, bold=True, align="center")
        shade(cell, "D9E2F3")
        set_cell_border(cell)
    mark_header(table.rows[0])
    prevent_row_split(table.rows[0])
    for r, row in enumerate(rows):
        prevent_row_split(table.rows[r + 1])
        for c, value in enumerate(row):
            cell = table.rows[r + 1].cells[c]
            align = "left" if c == 0 and body_align == "first-left" else body_align
            if body_align == "first-left":
                align = "left" if c == 0 else "center"
            set_cell_text(cell, value, size=font_size, bold=False, align=align)
            set_cell_border(cell)
    set_widths(table, widths)
    return table


def add_spec(doc, caption, rows):
    add_caption(doc, caption)
    add_table(
        doc,
        ["Элемент", "Содержание"],
        rows,
        [4.2, 12.3],
        font_size=11,
        body_align="left",
    )


def add_picture(doc, path, width_cm=15.5):
    p = doc.add_paragraph()
    set_paragraph_format(p, align="center", indent=False, before=6, after=2)
    run = p.add_run()
    run.add_picture(path, width=Cm(width_cm))


def setup_styles(doc):
    normal = doc.styles["Normal"]
    normal.font.name = "Times New Roman"
    normal.font.size = Pt(14)
    normal.font.color.rgb = RGBColor(0, 0, 0)
    rPr = normal.element.get_or_add_rPr()
    rFonts = rPr.find(qn("w:rFonts"))
    if rFonts is None:
        rFonts = OxmlElement("w:rFonts")
        rPr.append(rFonts)
    for attr in ("w:ascii", "w:hAnsi", "w:cs", "w:eastAsia"):
        rFonts.set(qn(attr), "Times New Roman")
    pf = normal.paragraph_format
    pf.line_spacing = 1.5
    pf.space_after = Pt(0)
    pf.space_before = Pt(0)


def setup_section(doc):
    section = doc.sections[0]
    section.page_width = Mm(210)
    section.page_height = Mm(297)
    section.left_margin = Mm(30)
    section.right_margin = Mm(15)
    section.top_margin = Mm(20)
    section.bottom_margin = Mm(20)
    section.different_first_page_header_footer = True
    section.footer.is_linked_to_previous = False
    p = section.footer.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = p.add_run()
    set_run_font(run, size=12)
    fld1 = OxmlElement("w:fldChar")
    fld1.set(qn("w:fldCharType"), "begin")
    instr = OxmlElement("w:instrText")
    instr.set(qn("xml:space"), "preserve")
    instr.text = " PAGE "
    fld2 = OxmlElement("w:fldChar")
    fld2.set(qn("w:fldCharType"), "end")
    run._r.append(fld1)
    run._r.append(instr)
    run._r.append(fld2)
    section.first_page_footer.paragraphs[0].text = ""


def title_page(doc):
    lines = [
        "Министерство науки и высшего образования Российской Федерации",
        "Федеральное государственное автономное образовательное учреждение",
        "высшего образования",
        "«Пермский национальный исследовательский",
        "политехнический университет»",
    ]
    for i, line in enumerate(lines):
        add_text(doc, line, align="center", indent=False, size=14, bold=(i == 0), before=0, after=0)
    add_text(doc, "", align="center", indent=False)
    for line in [
        "Факультет «Электротехнический факультет»",
        "Направление подготовки 09.03.04 «Программная инженерия»",
        "Профиль «Разработка программно-информационных систем»",
        "Кафедра «Информационные технологии и автоматизированные системы»",
    ]:
        add_text(doc, line, align="left", indent=False, size=14)
    add_text(doc, "", align="center", indent=False)
    add_text(doc, "Допускается к защите", align="right", indent=False)
    add_text(doc, "Зав. кафедрой", align="right", indent=False)
    add_text(doc, "_____________ / Р. А. Файзрахманов /", align="right", indent=False)
    add_text(doc, "«____» ______________ 2026 г.", align="right", indent=False)
    add_text(doc, "", align="center", indent=False)
    add_text(doc, "ВЫПУСКНАЯ КВАЛИФИКАЦИОННАЯ РАБОТА", align="center", indent=False, bold=True, before=12)
    add_text(doc, "", align="center", indent=False)
    add_text(
        doc,
        "на тему: Разработка автоматизированной системы построения геолого-технологических моделей нефтегазовых месторождений",
        align="center",
        indent=False,
        bold=True,
    )
    add_text(doc, "", align="center", indent=False, before=12)
    add_text(doc, "Состав ВКР:", align="center", indent=False)
    add_text(doc, "Пояснительная записка на ______ стр.", align="center", indent=False)
    add_text(doc, "Приложения на ______ стр.", align="center", indent=False)
    add_text(doc, "", align="center", indent=False)
    add_text(doc, "Пермь 2026", align="center", indent=False, before=18)


def assignment(doc):
    doc.add_page_break()
    for line in [
        "Министерство науки и высшего образования Российской Федерации",
        "Федеральное государственное автономное образовательное учреждение",
        "высшего образования",
        "«Пермский национальный исследовательский",
        "политехнический университет»",
    ]:
        add_text(doc, line, align="center", indent=False, size=14)
    add_text(doc, "Кафедра информационных технологий и автоматизированных систем", align="center", indent=False, before=8)
    add_text(doc, "", align="center", indent=False)
    add_text(doc, "УТВЕРЖДАЮ", align="right", indent=False, bold=True)
    add_text(doc, "Зав. кафедрой", align="right", indent=False)
    add_text(doc, "_____________ / Р. А. Файзрахманов /", align="right", indent=False)
    add_text(doc, "«____» ______________ 2026 г.", align="right", indent=False)
    add_text(doc, "З А Д А Н И Е", align="center", indent=False, bold=True, before=12)
    add_text(doc, "на выполнение выпускной квалификационной работы", align="center", indent=False)
    add_text(doc, "", align="left", indent=False)
    add_text(doc, "Фамилия, И.О.    Вековшинин Иван Николаевич", align="left", indent=False)
    add_text(doc, "Факультет    Электротехнический          Группа    РИС-23-2б", align="left", indent=False)
    add_text(doc, "Начало выполнения работы    10.09.2026 г.", align="left", indent=False)
    add_text(doc, "", align="left", indent=False)
    add_text(
        doc,
        "1. Форма и наименование темы ВКР: дипломный проект «Разработка автоматизированной системы построения геолого-технологических моделей нефтегазовых месторождений».",
        align="justify",
        indent=False,
    )
    add_text(
        doc,
        "(Утверждена приказом по университету от «____» __________ 20__ г. № ______)",
        align="left",
        indent=False,
    )
    add_text(
        doc,
        "2. Исходные данные: задание на разработку автоматизированной системы построения геолого-технологических моделей нефтегазовых месторождений.",
        align="justify",
        indent=False,
    )
    add_text(doc, "3. Содержание пояснительной записки", align="left", indent=False, before=6)
    add_text(doc, f"а) Цель исследования – {GOAL}.", align="justify", indent=True)
    add_text(doc, "б) Задачи:", align="left", indent=True)
    for task in TASKS:
        add_text(doc, task, align="justify", indent=True)
    add_text(doc, f"в) объект исследования – {OBJ};", align="justify", indent=True)
    add_text(doc, f"г) предмет исследования – {SUBJ};", align="justify", indent=True)
    add_text(doc, f"д) ожидаемые результаты – {RESULT}.", align="justify", indent=True)
    add_text(
        doc,
        "4. Дополнительные указания: принять участие во Всероссийской научно-технической конференции АСУИТ; сдать ВКР на кафедру ИТАС до 01.06.2027.",
        align="justify",
        indent=False,
        before=6,
    )
    add_text(doc, "5. Основная литература:", align="left", indent=False, before=6)
    for i, src in enumerate(SOURCES, 1):
        add_text(doc, f"{i}. {src}", align="justify", indent=False, size=12)
    add_text(doc, "", align="left", indent=False)
    add_text(doc, "Руководитель ВКР:", align="left", indent=False, before=8)
    add_text(doc, "канд. техн. наук, доцент каф. ИТАС            / О. А. Полякова /", align="left", indent=False)
    add_text(doc, "(должность)                                          (подпись)                 (фамилия, инициалы)", align="left", indent=False, size=12, italic=True)
    add_text(doc, "Консультант от предприятия:", align="left", indent=False, before=8)
    add_text(doc, "ведущий специалист ООО «Парма-Телеком»            / И. В. Калинин /", align="left", indent=False)
    add_text(doc, "(должность)                                          (подпись)                 (фамилия, инициалы)", align="left", indent=False, size=12, italic=True)
    add_text(doc, "Задание получил:", align="left", indent=False, before=8)
    add_text(doc, "10.09.2026                                            / И. Н. Вековшинин /", align="left", indent=False)
    add_text(doc, "(дата начала работы)                          (подпись студента)            (фамилия, инициалы)", align="left", indent=False, size=12, italic=True)

    add_text(doc, "Согласование работы", align="center", indent=False, bold=True, before=16)
    add_table(
        doc,
        ["Этап", "Подпись, дата", "Должность, Ф. И. О."],
        [
            ["Студент", "", "Вековшинин Иван Николаевич, группа РИС-23-2б"],
            ["Руководитель ВКР", "", "канд. техн. наук, доцент каф. ИТАС О. А. Полякова"],
            ["Консультант по предметной области", "", "ведущий специалист ООО «Парма-Телеком» И. В. Калинин"],
            ["Прохождение предзащиты", "", "канд. техн. наук, доцент каф. ИТАС О. А. Полякова"],
            ["Прохождение нормоконтроля", "", "ведущий инженер Д. А. Карлов"],
            ["Проверка на объём заимствований", "", "инженер Е. А. Хохрякова"],
        ],
        [5.2, 3.3, 8.0],
        font_size=11,
        body_align="left",
    )


def calendar(doc):
    doc.add_page_break()
    add_text(doc, "КАЛЕНДАРНЫЙ ГРАФИК ВЫПОЛНЕНИЯ", align="center", indent=False, bold=True)
    add_text(doc, "ВЫПУСКНОЙ КВАЛИФИКАЦИОННОЙ РАБОТЫ", align="center", indent=False, bold=True, after=8)
    add_table(
        doc,
        ["Наименование этапа", "Объём, %", "Начало", "Окончание"],
        [
            ["Сбор и анализ исходных данных, постановка задачи", "10", "10.09.2026", "31.10.2026"],
            ["Изучение теоретического материала; анализ и выбор методов и средств решения задачи", "20", "01.11.2026", "02.12.2026"],
            ["Разработка проектных решений и программных средств", "20", "03.12.2026", "18.01.2027"],
            ["Тестирование, постановка экспериментов, формулировка выводов", "15", "19.01.2027", "27.02.2027"],
            ["Оформление пояснительной записки", "25", "28.02.2027", "30.04.2027"],
            ["Представление работы на проверку и отзыв руководителя", "6", "01.05.2027", "17.05.2027"],
            ["Предварительная защита", "2", "18.05.2027", "29.05.2027"],
            ["Прохождение нормоконтроля", "1", "30.05.2027", "31.05.2027"],
            ["Представление работы на кафедру", "1", "01.06.2027", "01.06.2027"],
            ["Защита на заседании ГЭК", "–", "", ""],
        ],
        [8.3, 2.2, 3.0, 3.0],
        font_size=11,
        body_align="first-left",
    )
    add_text(doc, "", align="left", indent=False)
    add_text(doc, "Руководитель ВКР: канд. техн. наук, доцент каф. ИТАС О. А. Полякова _____________", align="left", indent=False, before=12)
    add_text(doc, "Задание получил: Вековшинин Иван Николаевич _____________", align="left", indent=False, before=8)


def introduction(doc):
    doc.add_page_break()
    add_text(doc, "ВВЕДЕНИЕ", align="center", indent=False, bold=True, before=0, after=12)
    add_text(
        doc,
        "Эффективность разработки нефтегазовых месторождений зависит от скорости и качества анализа промысловых данных. Инженеру регулярно нужны согласованные сведения о дебитах, давлениях, обводнённости и температуре скважин и о состоянии пласта. Эти сведения сводят в геолого-технологическую модель — цифровое описание пласта, скважин и объектов сбора, по которому сверяют историю разработки и готовят решения по режимам и мероприятиям.",
    )
    add_text(
        doc,
        "На предприятии такой анализ обычно опирается на тяжёлые десктопные пакеты гидродинамического и интегрированного моделирования (Petex IPM, tNavigator, Eclipse). Они необходимы для физического расчёта, но избыточны для ежедневной сверки факта с расчётной линией, поиска отклонений и короткого прогноза. Инженер запускает симулятор, выгружает результат в электронные таблицы и вручную сопоставляет строки. Закрытые форматы моделей не позволяют сделать независимое веб-приложение без лицензии вендора, поэтому аналитика остаётся привязанной к рабочей станции.",
    )
    add_text(
        doc,
        "Актуальной является разработка автоматизированной системы, которая принимает подготовленные выгрузки в открытом формате CSV, сохраняет их в базе данных и в браузере выполняет контроль качества, показ объектов на карте, ретроспективный расчёт, выявление аномалий, прогноз несколькими методами и выпуск отчёта. Физическое моделирование пласта и сети остаётся за специализированным программным обеспечением.",
    )
    add_text(doc, f"Объектом исследования являются {OBJ}.")
    add_text(doc, f"Предметом исследования являются {SUBJ}.")
    add_text(doc, f"Целью исследования является {GOAL}.")
    add_text(doc, "Для достижения поставленной цели поставлены следующие задачи:")
    for i, task in enumerate(TASKS, 1):
        add_text(doc, f"{i}) {task}")
    add_text(doc, f"Ожидаемые результаты: {RESULT}.")


def analysis(doc):
    doc.add_page_break()
    add_text(doc, "1 Анализ предметной области", align="center", indent=False, bold=True, before=0, after=12)

    add_text(doc, "1.1 Особенности разработки месторождений и роль геолого-технологической модели", align="left", indent=False, bold=True, before=12, after=6)
    add_text(
        doc,
        "Нефтегазовое месторождение — природно-техническая система: пласты-коллекторы, добывающие и нагнетательные скважины, объекты сбора и подготовки. Задача разработки — удерживать добычу и повышать коэффициент извлечения, опираясь на фактические замеры, а не только на проектные ожидания.",
    )
    add_text(
        doc,
        "Геолого-технологическая модель связывает три уровня описания. Модель пласта задаёт запасы, давление и насыщенность. Модель скважины описывает поток от забоя к устью. Модель наземной сети описывает сбор продукции. Модель строят по геологическим данным, затем адаптируют к истории дебитов и давлений и только после этого используют для прогноза.",
    )
    add_text(
        doc,
        "Полный физический пересчёт такой модели дорог по времени и лицензиям. Для оперативной работы инженеру чаще нужен другой контур: принять уже подготовленную историю, проверить её, сравнить факт с расчётной линией, отметить аномалии и оценить короткий прогноз. Именно этот контур является предметом автоматизации. Разрабатываемая система не заменяет гидродинамический симулятор и не читает его закрытые файлы.",
    )

    add_text(doc, "1.2 Текущий процесс анализа. Модель «AS-IS»", align="left", indent=False, bold=True, before=12, after=6)
    add_text(
        doc,
        "Текущий процесс на нефтегазодобывающем предприятии разбит между учётными выгрузками, симулятором и электронными таблицами. Схема процесса приведена на рисунке 1.1.",
    )
    add_picture(doc, os.path.join(FIG, "fig_asis.png"))
    add_caption(doc, "Рисунок 1.1 – Схема процесса анализа показателей месторождения «AS-IS»")
    add_text(doc, "Шаг 1. Сбор и подготовка исходных данных. Инженер собирает дебиты, давления и статусы из учётных систем, выгружает их в промежуточные файлы и вручную проверяет полноту.")
    add_text(doc, "Шаг 2. Загрузка в симулятор и физический расчёт. В пакете интегрированного моделирования считаются свойства флюида, поток в стволе, материальный баланс пласта и гидравлика сети. Расчёт занимает время и требует лицензии.")
    add_text(doc, "Шаг 3. Адаптация модели. Инженер вручную подбирает коэффициенты, пока расчёт сходится с замерами. Это итерации «проб и ошибок».")
    add_text(doc, "Шаг 4. Сведение в электронной таблице. Для ретроспективы результаты выгружают из симулятора и по каждой скважине и дате сопоставляют факт с расчётом.")
    add_text(doc, "Шаг 5. Поиск аномалий и прогноз. Отклонения ищут по графикам визуально. Прогноз требует нового сценария в симуляторе и повторной выгрузки.")
    add_text(doc, "Недостатки процесса сведены в таблице 1.1.")
    add_caption(doc, "Таблица 1.1 – Недостатки текущего процесса анализа")
    add_table(
        doc,
        ["№", "Недостаток", "Следствие для инженера"],
        [
            ["1", "Ручной перенос между симулятором и таблицами", "Время уходит на копирование, растут ошибки"],
            ["2", "Нет единого окна", "Данные, модель и графики лежат в разных программах"],
            ["3", "Симулятор избыточен для сверки и тренда", "Простая задача ждёт полного физического расчёта"],
            ["4", "Закрытые форматы модели", "Нельзя построить независимый веб-доступ без лицензии"],
            ["5", "Только десктоп и рабочая станция", "Результат нельзя быстро открыть с другого места"],
            ["6", "Аномалии ищутся визуально", "Нет единого порога и повторяемого правила"],
            ["7", "Прогноз завязан на новый сценарий симулятора", "Короткая оценка добычи требует полного пересчёта"],
        ],
        [1.3, 7.2, 8.0],
        font_size=11,
        body_align="left",
    )
    add_text(
        doc,
        "Отсюда следует потребность в отдельной системе оперативного анализа: она забирает подготовленные таблицы, а физический расчёт оставляет симулятору.",
        before=8,
    )

    add_text(doc, "1.3 Форматы входных и выходных данных", align="left", indent=False, bold=True, before=12, after=6)
    add_text(
        doc,
        "Источник инженерных расчётов в текущем процессе — пакет Petex IPM (модули GAP, PROSPER, MBAL) и смежные симуляторы. Их архивы содержат закрытые или специализированные файлы: .MBI (модель материального баланса), .Out (результаты расчёта скважины), .tpd и .vlp (таблицы кривых подъёма), файлы гидродинамической сетки. Открытой спецификации у бинарных файлов Petex нет, чтение завязано на лицензию и программный интерфейс вендора. Для оперативной аналитики эти файлы ещё и избыточны: в них хранятся настройки корреляций и промежуточные итерации.",
    )
    add_text(
        doc,
        "Поэтому на вход системы принят открытый обмен: ZIP-архив с CSV. Разделитель запятая или точка с запятой определяется по строке заголовка. Обязательные имена файлов — wells_topology.csv, history.csv и plasts.csv; файл pvt.csv необязателен. Строка истории, у которой идентификатор скважины отсутствует в паспорте скважин, не загружается.",
    )
    add_text(doc, "Состав файла паспорта скважин приведён в таблице 1.2. Координаты используются и для географической карты, и для локальной схемы.")
    add_caption(doc, "Таблица 1.2 – Структура файла wells_topology.csv")
    add_table(
        doc,
        ["Колонка", "Обяз.", "Содержание"],
        [
            ["ID", "да", "Идентификатор объекта"],
            ["Name", "да", "Наименование"],
            ["Type", "да", "Тип: скважина, INJ / INJECTION (нагнетательная), UKPG / GCP (пункт сбора)"],
            ["Status", "да", "Active и иные статусы; на карте Active выделяется отдельно"],
            ["CoordX", "да", "Координата X или долгота"],
            ["CoordY", "да", "Координата Y или широта"],
            ["PlastID", "нет", "Идентификатор пласта; неизвестный пласт не привязывается"],
        ],
        [3.2, 2.0, 11.3],
        font_size=11,
        body_align="left",
    )
    add_text(doc, "История замеров — временной ряд по скважине (таблица 1.3). Обводнённость по скважине в файл не входит: она считается по дебитам жидкости и воды уже в системе.", before=8)
    add_caption(doc, "Таблица 1.3 – Структура файла history.csv")
    add_table(
        doc,
        ["Колонка", "Показатель", "Единица"],
        [
            ["Date", "Дата замера", "дата"],
            ["WellID", "Скважина из паспорта", "идентификатор"],
            ["Q_oil", "Дебит нефти", "т/сут"],
            ["Q_liquid", "Дебит жидкости", "м³/сут"],
            ["Q_gas", "Дебит газа", "тыс. м³/сут"],
            ["Q_water", "Дебит воды", "м³/сут"],
            ["P_bhp", "Забойное давление", "атм"],
            ["P_whp", "Устьевое давление", "атм"],
            ["Temperature", "Температура", "°C"],
        ],
        [4.0, 7.5, 5.0],
        font_size=11,
        body_align="left",
    )
    add_text(doc, "Геологические свойства пластов задаёт файл plasts.csv (таблица 1.4). Площадь, толщина, насыщенности и запасы могут отсутствовать.", before=8)
    add_caption(doc, "Таблица 1.4 – Структура файла plasts.csv")
    add_table(
        doc,
        ["Колонка", "Обяз.", "Содержание"],
        [
            ["PlastID", "да", "Идентификатор пласта"],
            ["Name", "да", "Наименование"],
            ["FluidType", "нет", "Тип флюида, по умолчанию Oil"],
            ["InitialPressure", "да", "Начальное пластовое давление"],
            ["CurrentPressure", "да", "Текущее пластовое давление"],
            ["Porosity", "да", "Пористость"],
            ["Permeability", "да", "Проницаемость, мД"],
            ["Area, Thickness", "нет", "Площадь и толщина"],
            ["OilSaturation, GasSaturation", "нет", "Насыщенности"],
            ["InitialOilReserves, InitialGasReserves", "нет", "Начальные запасы нефти и газа"],
        ],
        [6.2, 2.0, 8.3],
        font_size=11,
        body_align="left",
    )
    add_text(
        doc,
        "Файл pvt.csv задаёт свойства флюида одной строкой. Заголовки распознаются по фрагментам имён: oil_density, gas_density, bo, bg, rs (допускаются близкие варианты). Если колонка не найдена, подставляется типовое значение: плотность нефти 0,85 т/м³, плотность газа 0,75, Bo = 1,2, Bg = 0,005, газовый фактор 80 м³/м³. Состав фиксируется в таблице 1.5.",
        before=8,
    )
    add_caption(doc, "Таблица 1.5 – Состав файла pvt.csv")
    add_table(
        doc,
        ["Параметр", "Как ищется в заголовке", "Если колонки нет"],
        [
            ["Плотность нефти", "oil_density, rho_oil, density_oil", "0,85 т/м³"],
            ["Плотность газа", "gas_density, rho_gas, density_gas", "0,75"],
            ["Объёмный коэффициент нефти Bo", "bo, oil_fvf", "1,2"],
            ["Объёмный коэффициент газа Bg", "bg, gas_fvf", "0,005"],
            ["Газовый фактор Rs", "rs, gor, solution", "80 м³/м³"],
        ],
        [5.5, 6.5, 4.5],
        font_size=11,
        body_align="left",
    )
    add_text(doc, "После загрузки пользователь получает следующие результаты.", before=8)
    add_text(doc, "Карта объектов. Библиотека Leaflet [9] показывает скважины, нагнетательные скважины и пункты сбора. Если среди объектов есть пункт сбора (тип UKPG, GCP или GTM), к ближайшему такому пункту строятся ортогональные линии. Активный статус и простой различаются цветом. Если все координаты лежат в диапазоне географических градусов, используется картографическая подложка, иначе — локальная схема.")
    add_text(doc, "Таблицы и контроль качества. Факт по скважинам за период; отдельно — пропуски больше одних суток, повтор даты и выбросы дебита нефти (при пяти и более точках отклонение больше трёх стандартных отклонений от среднего).")
    add_text(doc, "Ретроспектива. За выбранный период строится расчётная линия линейной регрессии q = kx + b, где x — номер суток. Относительное отклонение факта от линии сравнивается с порогом. По умолчанию порог 10 %: день считается аномальным, если модуль относительного отклонения строго больше порога. Окно «на дату актуальности» по умолчанию — 30 суток, пользователь может задать свой интервал.")
    add_text(doc, "Прогноз. На горизонт от 1 до 365 суток (по умолчанию 30) считаются методы: гиперболический и экспоненциальный Арпса [8], продолжение расчётной линии, скользящее среднее (окно от 2 до 60 суток, по умолчанию 3) и линейный тренд МНК [5, 6]. Лучший метод выбирается по минимальной средней абсолютной ошибке на истории. Для кривых Арпса выводятся параметры падения и, где они посчитаны, полосы P10, P50 и P90.")
    add_text(doc, "Пласт. Та же логика ретроспективы и прогноза применяется к давлению, остаточным запасам, КИН и КИГ, дебитам пласта, обводнённости, пористости и проницаемости. По остаточным запасам и текущему отбору оценивается срок выработки.")
    add_text(doc, "Закачка и обводнённость. По фонду считаются средняя закачка, отбор жидкости и нефти, средняя обводнённость и коэффициент компенсации.")
    add_text(doc, "Мероприятия. Ведутся ГРП, ЗБС, ОПЗ, перевод на горизонтальный ствол, поддержание пластового давления и прочие работы: план, статус, ожидаемый и фактический прирост дебита нефти, срок затухания эффекта (по умолчанию 180 суток). Отдельно ранжируются скважины-кандидаты по падению дебита нефти и росту обводнённости.")
    add_text(doc, "Отчёт. Результат актуализации выгружается в XLSX (сводка, выводы, аномалии, ретроспектива, прогноз, пласт, графики) и в PDF альбомной ориентации.")
    add_text(doc, "Таким образом, система работает не с бинарной моделью симулятора, а с четырьмя согласованными таблицами. Это снимает лицензионную зависимость и оставляет за инженером подготовку выгрузки.")

    add_text(doc, "1.4 Существующие решения", align="left", indent=False, bold=True, before=12, after=6)
    add_text(doc, "Для сопоставления взяты средства, которыми на практике закрывают моделирование и просмотр промысловых данных.")
    add_text(doc, "Petex IPM — отраслевой набор интегрированного моделирования: сеть (GAP), скважина (PROSPER), материальный баланс (MBAL). Сильная физика и признание в отрасли сочетаются с закрытыми файлами, высокой стоимостью лицензии и десктопным интерфейсом.")
    add_text(doc, "tNavigator — гидродинамический симулятор с модулем наземной сети и быстрым счётом на графических процессорах. Для ежедневной сверки короткой истории он избыточен и требует отдельного обучения.")
    add_text(doc, "Eclipse — эталонный симулятор пласта. Точность расчёта высокая, интерфейс ориентирован на текстовые задания и крупные модели, а не на оперативный просмотр скважин в браузере.")
    add_text(doc, "Платформы бизнес-аналитики (Power BI, Tableau) хорошо рисуют графики по готовым таблицам, но не знают промысловых сущностей: пласта, фонда, кривой падения Арпса, карты сбора и порога аномалии.")
    add_text(doc, "Сравнение по критериям оперативной задачи приведено в таблице 1.6.")
    add_caption(doc, "Таблица 1.6 – Сравнение средств анализа показателей месторождения")
    add_table(
        doc,
        ["Критерий", "Petex IPM", "tNavigator", "Eclipse", "BI-платформы", "Разрабатываемая система"],
        [
            ["Физический расчёт пласта и сети", "да", "да", "да", "нет", "нет, не входит в задачу"],
            ["Сверка факта с расчётной линией", "через выгрузку", "через выгрузку", "через выгрузку", "вручную", "да"],
            ["Прогноз кривыми падения", "сценарий симулятора", "сценарий симулятора", "сценарий симулятора", "нет", "да, несколько методов"],
            ["Веб-доступ без установки клиента", "нет", "нет", "нет", "частично", "да"],
            ["Обмен открытым CSV", "нет", "ограничен", "текстовые deck-файлы", "да", "да"],
            ["Карта объектов в браузере", "нет", "в составе симулятора", "нет", "ограниченно", "да"],
            ["Лицензия вендора на каждый просмотр", "да", "да", "да", "лицензия BI", "нет"],
        ],
        [3.3, 2.5, 2.6, 2.6, 2.5, 3.0],
        font_size=9,
        body_align="left",
    )
    add_text(
        doc,
        "Ни одно из рассмотренных средств не закрывает одновременно открытый обмен CSV, ретроспективу с порогом аномалии, несколько методов прогноза и карту объектов в браузере без лицензии симулятора. Это обосновывает собственную систему. Она не конкурирует с симулятором в физическом счёте.",
        before=8,
    )

    add_text(doc, "1.5 Бизнес-требования", align="left", indent=False, bold=True, before=12, after=6)
    add_text(doc, "Бизнес-требования фиксируют, какой результат нужен предприятию. Связь с недостатками таблицы 1.1 показана в таблице 1.7.")
    add_caption(doc, "Таблица 1.7 – Связь недостатков процесса «AS-IS» с бизнес-требованиями")
    add_table(
        doc,
        ["Недостаток (табл. 1.1)", "Требование", "Формулировка"],
        [
            ["3, 7", "БТ-1", "Оперативная ретроспектива и прогноз без запуска симулятора на каждую проверку"],
            ["1, 2", "БТ-2", "Одно веб-приложение: загрузка, карта, расчёт, прогноз, отчёт"],
            ["4", "БТ-3", "Вход — ZIP с CSV, без чтения закрытых файлов Petex"],
            ["5", "БТ-4", "Карта объектов по координатам паспорта, в том числе линии к пункту сбора"],
            ["6", "БТ-5", "Автоматическое отклонение от расчётной линии и флаг аномалии по порогу"],
            ["7", "БТ-6", "Несколько методов прогноза и выбор лучшего по ошибке на истории"],
            ["5", "БТ-7", "Работа в браузере, разграничение ролей"],
            ["1", "БТ-8", "Выгрузка отчёта в XLSX и PDF"],
            ["6", "БТ-9", "Учёт геолого-технических мероприятий и список скважин-кандидатов"],
            ["1", "БТ-10", "Контроль пропусков, дублей и выбросов до интерпретации"],
        ],
        [3.6, 2.0, 10.9],
        font_size=10,
        body_align="left",
    )
    add_text(doc, "БТ-1. Система должна давать ретроспективу и короткий прогноз по загруженной истории без физического пересчёта в симуляторе.", before=8)
    add_text(doc, "БТ-2. Загрузка, контроль качества, карта, таблицы, графики, прогноз, мероприятия и отчёт выполняются в одном приложении.")
    add_text(doc, "БТ-3. Обмен с внешними системами идёт через CSV в составе ZIP-архива.")
    add_text(doc, "БТ-4. По паспорту объектов строится карта: скважины, нагнетательный фонд, пункты сбора и линии к ближайшему пункту сбора.")
    add_text(doc, "БТ-5. Для выбранного периода система строит расчётную линию, считает относительное отклонение и помечает аномалию при превышении порога.")
    add_text(doc, "БТ-6. Прогноз строится несколькими методами, включая кривые Арпса; метод с меньшей ошибкой на истории выделяется как лучший.")
    add_text(doc, "БТ-7. Доступ — через браузер после входа. Роли различают просмотр, правку геологии, правку модели и смену статуса.")
    add_text(doc, "БТ-8. Итог актуализации выгружается в XLSX и PDF.")
    add_text(doc, "БТ-9. По модели ведутся мероприятия (ГРП, ЗБС, ОПЗ, горизонтальный ствол, поддержание давления и прочие) и ранжируются кандидаты на них.")
    add_text(doc, "БТ-10. До расчётов пользователь видит пропуски, повтор дат и выбросы дебита нефти.")

    add_text(doc, "1.6 Функциональные требования", align="left", indent=False, bold=True, before=12, after=6)
    add_text(doc, "Функциональные требования раскрывают бизнес-требования как действия пользователя. Укрупнённая диаграмма прецедентов приведена на рисунке 1.2, реестр — в таблице 1.8. Спецификации основных прецедентов — в таблицах 1.9–1.16. Целевая модель процесса «TO-BE» в нотации диаграммы деятельности строится в конструкторском разделе на основе этих требований.")
    add_picture(doc, os.path.join(FIG, "fig_usecase.png"), width_cm=15.2)
    add_caption(doc, "Рисунок 1.2 – Диаграмма прецедентов автоматизированной системы")
    add_caption(doc, "Таблица 1.8 – Реестр прецедентов")
    add_table(
        doc,
        ["Код", "Прецедент", "Актор", "Связь"],
        [
            ["П-1", "Войти в систему", "любая роль", "БТ-7, ФТ-1"],
            ["П-2", "Создать модель и загрузить ZIP", "инженер, администратор", "БТ-2, БТ-3, ФТ-2"],
            ["П-3", "Проверить качество данных", "любая роль", "БТ-10, ФТ-3"],
            ["П-4", "Просмотреть и править замеры и скважины", "инженер, геолог, администратор", "БТ-2, ФТ-4"],
            ["П-5", "Показать карту объектов", "любая роль", "БТ-4, ФТ-5"],
            ["П-6", "Выполнить ретроспективу", "любая роль", "БТ-1, БТ-5, ФТ-6"],
            ["П-7", "Построить прогноз", "любая роль", "БТ-6, ФТ-7"],
            ["П-8", "Оценить пласт и срок выработки", "любая роль", "БТ-1, ФТ-8"],
            ["П-9", "Посмотреть закачку и обводнённость", "любая роль", "БТ-2, ФТ-9"],
            ["П-10", "Сформировать отчёт", "любая роль", "БТ-8, ФТ-10"],
            ["П-11", "Вести мероприятия и кандидатов", "инженер, руководитель, администратор", "БТ-9, ФТ-11"],
        ],
        [1.6, 7.2, 4.5, 3.2],
        font_size=10,
        body_align="left",
    )

    specs = [
        (
            "Таблица 1.9 – Спецификация прецедента «Войти в систему»",
            [
                ["Идентификатор", "П-1 (ФТ-1)"],
                ["Актор", "Администратор, инженер, геолог, руководитель"],
                ["Предусловия", "Учётная запись создана и не заблокирована"],
                ["Основной поток", "Пользователь вводит логин и пароль. Система сверяет хеш пароля, открывает сеанс на 12 часов со скользящим продлением и пускает в каталог моделей. Роль определяет, какие правки доступны."],
                ["Альтернативы", "Неверная пара логин/пароль или неактивная учётная запись — остаться на странице входа с сообщением об ошибке. Страницы кроме входа без сеанса недоступны."],
                ["Постусловия", "В сеансе есть отображаемое имя и роль"],
            ],
        ),
        (
            "Таблица 1.10 – Спецификация прецедента «Загрузить модель»",
            [
                ["Идентификатор", "П-2 (ФТ-2)"],
                ["Актор", "Инженер, администратор"],
                ["Предусловия", "Пользователь вошёл в систему"],
                ["Основной поток", "Пользователь задаёт наименование модели, при необходимости месторождение, группу, дату актуальности и комментарий и передаёт ZIP. Система распаковывает архив, находит CSV, загружает пласты, скважины, историю и при наличии PVT, сохраняет файлы модели."],
                ["Альтернативы", "Файл не выбран, имя пустое или в архиве нет CSV — загрузка отклоняется с текстом причины. Строка истории с неизвестной скважиной пропускается. Неизвестный PlastID не привязывается. Повторный идентификатор скважины или пласта в той же модели не создаётся второй раз."],
                ["Постусловия", "Модель в статусе загрузки, данные доступны для анализа"],
            ],
        ),
        (
            "Таблица 1.11 – Спецификация прецедента «Проверить качество данных»",
            [
                ["Идентификатор", "П-3 (ФТ-3)"],
                ["Актор", "Любой вошедший пользователь"],
                ["Предусловия", "У модели есть история замеров"],
                ["Основной поток", "Система по каждой скважине ищет повтор календарной даты, разрыв больше одних суток и, если точек не меньше пяти, выброс дебита нефти со стандартным отклонением больше трёх. Пользователь видит число пропусков, дублей и выбросов и перечень замечаний."],
                ["Альтернативы", "Истории нет — замечания не формируются. Короткий ряд (меньше пяти точек) не проверяется на выбросы."],
                ["Постусловия", "Замечания можно учесть до ретроспективы и прогноза"],
            ],
        ),
        (
            "Таблица 1.12 – Спецификация прецедента «Показать карту объектов»",
            [
                ["Идентификатор", "П-5 (ФТ-5)"],
                ["Актор", "Любой вошедший пользователь"],
                ["Предусловия", "В паспорте есть объекты с координатами"],
                ["Основной поток", "Система определяет, географические координаты или локальные. Пункты сбора, нагнетательные и добывающие скважины получают разные знаки. При наличии пункта сбора строятся ортогональные линии к ближайшему пункту. Цвет линии зависит от статуса Active."],
                ["Альтернативы", "Нет координат — карта не строится. Нет пункта сбора — показываются только точки, без линий."],
                ["Постусловия", "Пользователь видит взаимное расположение объектов выбранной модели"],
            ],
        ),
        (
            "Таблица 1.13 – Спецификация прецедента «Выполнить ретроспективу»",
            [
                ["Идентификатор", "П-6 (ФТ-6)"],
                ["Актор", "Любой вошедший пользователь"],
                ["Предусловия", "Выбраны модель, скважина или пласт и период"],
                ["Основной поток", "Система оставляет фактические точки периода и строит линию q = kx + b методом наименьших квадратов по номеру суток. Для каждой даты считает абсолютное и относительное отклонение. Если модуль относительного отклонения больше порога (по умолчанию 10 %, порог задаётся в конфигурации), день помечается как аномалия. Результат выводится таблицей и графиком."],
                ["Альтернативы", "В периоде нет замеров — расчёт не строится, пользователь получает сообщение. Расчёт «на дату актуальности» без явного интервала берёт окно 30 суток."],
                ["Постусловия", "Есть расчётная линия, отклонения и число аномальных дней"],
            ],
        ),
        (
            "Таблица 1.14 – Спецификация прецедента «Построить прогноз»",
            [
                ["Идентификатор", "П-7 (ФТ-7)"],
                ["Актор", "Любой вошедший пользователь"],
                ["Предусловия", "По выбранному параметру в периоде есть фактические точки"],
                ["Основной поток", "Пользователь задаёт горизонт и набор методов: гиперболический Арпс, экспоненциальный Арпс, продолжение расчётной линии, скользящее среднее, линейный тренд. Горизонт ограничивается диапазоном 1–365 суток, окно среднего — 2–60. Система считает подгонку на истории, среднюю абсолютную ошибку и будущие точки. Метод с наименьшей ошибкой отмечается как лучший. Для Арпса при наличии расчёта показываются P10, P50 и P90."],
                ["Альтернативы", "Нет факта по параметру — прогноз не строится. Если методы не выбраны, используется гиперболический Арпс."],
                ["Постусловия", "Есть прогнозные точки, формулы и ошибка каждого метода"],
            ],
        ),
        (
            "Таблица 1.15 – Спецификация прецедента «Сформировать отчёт»",
            [
                ["Идентификатор", "П-10 (ФТ-10)"],
                ["Актор", "Любой вошедший пользователь"],
                ["Предусловия", "Выполнены ретроспектива и, при необходимости, прогноз по скважине или пласту"],
                ["Основной поток", "Система собирает сводку, текстовые выводы, аномалии, таблицу ретроспективы, прогноз, показатели пласта и графики. Пользователь скачивает книгу XLSX или PDF альбомного формата."],
                ["Альтернативы", "Прогноз не запускался — лист прогноза в книгу не включается."],
                ["Постусловия", "Файл отчёта получен на компьютер пользователя"],
            ],
        ),
        (
            "Таблица 1.16 – Спецификация прецедента «Вести мероприятия»",
            [
                ["Идентификатор", "П-11 (ФТ-11)"],
                ["Актор", "Инженер и администратор создают записи; руководитель может менять статус; геолог просматривает"],
                ["Предусловия", "Модель загружена"],
                ["Основной поток", "Пользователь создаёт мероприятие: тип (ГРП, ЗБС, ОПЗ, горизонтальный ствол, поддержание давления, прочее), скважину или пласт, плановую дату, ожидаемый прирост дебита нефти и срок затухания эффекта. Статусы: запланировано, выполняется, выполнено, отменено. Система показывает ранжированный список кандидатов по падению дебита нефти и росту обводнённости."],
                ["Альтернативы", "Роли без права правки видят список, но не сохраняют изменения."],
                ["Постусловия", "Мероприятие связано с моделью и доступно в последующем анализе эффекта"],
            ],
        ),
    ]
    for caption, rows in specs:
        add_spec(doc, caption, rows)

    add_text(
        doc,
        "Отдельно фиксируются функции, которые не выделены в самостоятельные таблицы спецификаций, но обязательны. ФТ-4: просмотр и правка скважины и замера в пределах роли (геолог правит геологию, инженер — модель). ФТ-8: ретроспектива и прогноз по параметрам пласта и оценка срока выработки по остаточным запасам и текущему отбору. ФТ-9: сводка по закачке, отбору и коэффициенту компенсации.",
        before=8,
    )

    add_text(doc, "1.7 Нефункциональные требования", align="left", indent=False, bold=True, before=12, after=6)
    add_text(doc, "Нефункциональные требования задают ограничения, без которых функциональные требования нельзя принять. Они сведены в таблице 1.17. Числовые границы взяты из правил, которые система должна соблюдать, а не из отдельного нагрузочного испытания: испытание относится к технологическому разделу.")
    add_caption(doc, "Таблица 1.17 – Нефункциональные требования")
    add_table(
        doc,
        ["Код", "Группа", "Требование"],
        [
            ["НФТ-1", "Доступ", "Клиент — современный браузер. Отдельная установка приложения на компьютер пользователя не требуется"],
            ["НФТ-2", "Сеанс", "Вход по логину и паролю, сеанс 12 часов со скользящим продлением. Без входа доступны только страница входа и страница ошибки"],
            ["НФТ-3", "Роли", "Администратор и инженер редактируют модель; геолог — скважины и замеры; руководитель меняет статус. Остальные операции просмотра доступны всем вошедшим"],
            ["НФТ-4", "Расчёт", "Порог аномалии задаётся конфигурацией, значение по умолчанию — 10 %. Аномалия — строгое превышение модуля относительного отклонения"],
            ["НФТ-5", "Прогноз", "Горизонт от 1 до 365 суток, окно скользящего среднего от 2 до 60 суток. Значения вне диапазона приводятся к границе"],
            ["НФТ-6", "Данные", "Хранение в PostgreSQL [2], доступ через Entity Framework Core [3]. Прикладная логика — ASP.NET Core Razor Pages на C# [1, 4]"],
            ["НФТ-7", "Надёжность ввода", "Пустой файл, пустое имя модели и архив без CSV отклоняются с сообщением на русском языке. Загрузка модели выполняется в одной транзакции"],
            ["НФТ-8", "Отчёт", "XLSX пригоден для дальнейшей работы в табличном редакторе, PDF — для печати и согласования"],
            ["НФТ-9", "Совместимость", "Графики строятся средствами Chart.js [10], карта — Leaflet [9]. Координаты вне географического диапазона отображаются как локальная схема, а не как ошибка"],
            ["НФТ-10", "Эксплуатация", "Вне режима разработки включаются принудительное защищённое соединение и страница ошибки без вывода служебного стека пользователю"],
        ],
        [1.8, 3.2, 11.5],
        font_size=10,
        body_align="left",
    )

    add_text(doc, "1.8 Выводы по разделу", align="left", indent=False, bold=True, before=12, after=6)
    add_text(doc, "Анализ предметной области даёт следующие выводы.")
    add_text(doc, "Оперативный анализ показателей месторождения сегодня разорван между симулятором и электронными таблицами. Симулятор нужен для физического расчёта и избыточен для сверки, поиска аномалий и короткого прогноза.")
    add_text(doc, "Закрытые файлы Petex и аналогов нельзя принять входом независимой системы. Входом принят ZIP с CSV фиксированных имён и колонок: паспорт объектов, история, пласты и необязательный PVT.")
    add_text(doc, "Рассмотренные симуляторы и BI-платформы не закрывают вместе открытый обмен, порог аномалии, несколько методов прогноза с оценкой ошибки и карту объектов в браузере. Собственная система этот набор закрывает и не подменяет гидродинамический расчёт.")
    add_text(doc, "Сформулированы десять бизнес-требований, одиннадцать функциональных требований с диаграммой прецедентов и спецификациями, а также десять нефункциональных требований. Ретроспектива описана как линейная регрессия за выбранный период, прогноз — как набор методов Арпса, расчётной линии, скользящего среднего и линейного тренда с выбором по средней абсолютной ошибке.")
    add_text(doc, "Эти требования являются основанием для модели «TO-BE», архитектуры, базы данных и интерфейса в конструкторском разделе и для технического задания по ГОСТ 34.602–2020 [7].")


def main():
    os.makedirs(FIG, exist_ok=True)
    make_asis(os.path.join(FIG, "fig_asis.png"))
    make_usecase(os.path.join(FIG, "fig_usecase.png"))
    doc = Document()
    setup_styles(doc)
    setup_section(doc)
    title_page(doc)
    assignment(doc)
    calendar(doc)
    introduction(doc)
    analysis(doc)
    doc.save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()
