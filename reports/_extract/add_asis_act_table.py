# -*- coding: utf-8 -*-
"""Add AS-IS activity step table. Does not change page setup or existing styles."""
import re
from copy import deepcopy
from docx import Document
from docx.oxml.ns import qn
from docx.shared import Pt, RGBColor

PATH = r"c:\7semestr\DIPLOM\GTM\reports\diplom1_правки.docx"
W = "{http://schemas.openxmlformats.org/wordprocessingml/2006/main}"


def set_text(paragraph, text):
    runs = paragraph.runs
    if not runs:
        paragraph.add_run(text)
        return
    runs[0].text = text
    for run in runs[1:]:
        run._r.getparent().remove(run._r)


def insert_after(element, template_p, text):
    new_p = deepcopy(template_p._p)
    texts = new_p.findall(".//" + W + "t")
    texts[0].text = text
    for extra in texts[1:]:
        extra.text = ""
    element.addnext(new_p)
    return new_p


def set_cell(cell, text):
    p = cell.paragraphs[0]
    set_text(p, text)


def add_grid_table(doc, after_el, headers, rows):
    table = doc.add_table(rows=1 + len(rows), cols=len(headers))
    table.style = "Table Grid"
    for i, head in enumerate(headers):
        set_cell(table.rows[0].cells[i], head)
        for run in table.rows[0].cells[i].paragraphs[0].runs:
            run.bold = True
            run.font.name = "Times New Roman"
            run.font.size = Pt(10)
    for r, row in enumerate(rows):
        for c, value in enumerate(row):
            set_cell(table.rows[r + 1].cells[c], value)
            for run in table.rows[r + 1].cells[c].paragraphs[0].runs:
                run.font.name = "Times New Roman"
                run.font.size = Pt(10)
                run.font.color.rgb = RGBColor(0, 0, 0)
    after_el.addnext(table._tbl)
    return table._tbl


def bump_from_12(text):
    """Old tables 1.2..1.10 become 1.3..1.11. Leave 1.1 and chapter 2."""
    def repl_range(m):
        a, b = int(m.group(1)), int(m.group(2))
        if a < 2:
            return m.group(0)
        return f"1.{a + 1}–1.{b + 1}"

    text = re.sub(r"1\.(\d+)–1\.(\d+)", repl_range, text)

    def one(m):
        n = int(m.group(2))
        if n < 2 or n > 10:
            return m.group(0)
        return f"{m.group(1)}1.{n + 1}"

    return re.sub(r"((?:Таблиц|таблиц)[аеы]? )1\.(\d+)(?!–|\d)", one, text)


def main():
    doc = Document(PATH)
    if any(p.text.startswith("Таблица 1.2 – Шаги диаграммы деятельности") for p in doc.paragraphs):
        print("already present")
        return

    cap_tpl = None
    body_tpl = None
    fig = None
    explain = None
    for p in doc.paragraphs:
        if p.text.startswith("Таблица 1.2 – Недостатки"):
            cap_tpl = p
        if p.text.startswith("Нефтегазовое месторождение"):
            body_tpl = p
        if p.text.startswith("Рисунок 1.2"):
            fig = p
        if p.text.startswith("Диаграмма деятельности на рисунке 1.2"):
            explain = p
    if not all([cap_tpl, body_tpl, fig, explain]):
        raise SystemExit("anchors not found")

    # shift existing 1.2+ references before inserting the new 1.2
    for p in doc.paragraphs:
        new = bump_from_12(p.text)
        if new != p.text:
            set_text(p, new)

    cap = insert_after(fig._p, cap_tpl, "Таблица 1.2 – Шаги диаграммы деятельности UML модели «AS-IS»")
    add_grid_table(
        doc,
        cap,
        ["Шаг", "Дорожка", "Действие", "Пояснение"],
        [
            ["1", "Инженер-технолог", "Собрать дебиты, давления и статусы", "Факт ещё не в одной системе, его собирают вручную"],
            ["2", "Инженер-технолог", "Подготовить файлы для расчёта", "Файлы готовятся под симулятор, не под открытый CSV"],
            ["3", "Симулятор Petex IPM", "Выполнить физический расчёт", "Считает сеть, скважину и пласт. Для ежедневной сверки это полный пересчёт"],
            ["4", "Инженер-технолог", "Сравнить расчёт с замерами", "Сходимость оценивает человек"],
            ["5", "Инженер-технолог", "Если сходимости нет — подобрать коэффициенты и вернуться к шагу 3", "Цикл повторяется в симуляторе"],
            ["6", "Электронная таблица", "Если сходимость есть — выгрузить факт и расчёт", "Данные уходят из пакета в другую программу"],
            ["7", "Электронная таблица", "Сопоставить строки и построить графики", "Сверка делается вручную"],
            ["8", "Электронная таблица", "Найти аномалии визуально", "Порога нет, вывод зависит от того, кто смотрит график"],
            ["9", "Симулятор Petex IPM", "Если нужен прогноз — создать прогнозный сценарий", "Короткий прогноз снова требует пересчёта модели"],
            ["10", "Электронная таблица", "Собрать отчёт", "Отчёт собирается из выгрузок и графиков"],
        ],
    )
    if "таблице 1.2" not in explain.text:
        set_text(explain, explain.text.rstrip() + " Шаги этой диаграммы приведены в таблице 1.2.")

    try:
        doc.save(PATH)
        print(PATH)
    except PermissionError:
        alt = PATH.replace(".docx", "_2.docx")
        doc.save(alt)
        print("LOCKED", alt)


if __name__ == "__main__":
    main()
