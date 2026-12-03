# -*- coding: utf-8 -*-
"""Vertical UML activity diagrams with vertical swimlanes: AS-IS and TO-BE."""
from pathlib import Path

OUT = Path(r"C:\7semestr\DIPLOM\GTM\reports\_extract\lanes_activity.drawio")

BOX = "rounded=1;whiteSpace=wrap;html=1;arcSize=14;fillColor=#ffffff;strokeColor=#000000;strokeWidth=1.4;fontSize=12;fontFamily=Times New Roman;"
DIA = "rhombus;whiteSpace=wrap;html=1;fillColor=#ffffff;strokeColor=#000000;strokeWidth=1.4;fontSize=12;fontFamily=Times New Roman;"
START = "ellipse;html=1;shape=startState;fillColor=#000000;strokeColor=#000000;"
END = "ellipse;html=1;shape=endState;fillColor=#000000;strokeColor=#000000;"
LANE = "rounded=0;whiteSpace=wrap;html=1;fillColor=#ffffff;strokeColor=#000000;strokeWidth=1.6;verticalAlign=top;align=center;fontStyle=1;fontSize=14;fontFamily=Times New Roman;spacingTop=6;"
FLOW = "edgeStyle=orthogonalEdgeStyle;rounded=0;html=1;endArrow=block;endFill=1;strokeColor=#000000;strokeWidth=1.3;fontSize=12;fontFamily=Times New Roman;labelBackgroundColor=#ffffff;"


def cell(cid, value, style, x, y, w, h):
    return (
        f'<mxCell id="{cid}" value="{value}" style="{style}" vertex="1" parent="1">'
        f'<mxGeometry x="{x}" y="{y}" width="{w}" height="{h}" as="geometry"/></mxCell>'
    )


def edge(cid, style, source, target, value="", points=None, extra=""):
    pts = ""
    if points:
        body = "".join(f'<mxPoint x="{x}" y="{y}"/>' for x, y in points)
        pts = f"<Array as=\"points\">{body}</Array>"
    val = f' value="{value}"' if value else ""
    return (
        f'<mxCell id="{cid}"{val} style="{style}{extra}" edge="1" parent="1" source="{source}" target="{target}">'
        f"<mxGeometry relative=\"1\" as=\"geometry\">{pts}</mxGeometry></mxCell>"
    )


def page(name, pid, w, h, body):
    return (
        f'<diagram name="{name}" id="{pid}">'
        f'<mxGraphModel dx="{w}" dy="{h}" grid="0" page="1" pageWidth="{w}" pageHeight="{h}" pageScale="1">'
        f"<root><mxCell id=\"0\"/><mxCell id=\"1\" parent=\"0\"/>{body}</root>"
        f"</mxGraphModel></diagram>"
    )


def asis():
    b = []
    b.append(cell("l1", "Инженер-технолог", LANE, 16, 12, 300, 1120))
    b.append(cell("l2", "Симулятор Petex IPM", LANE, 328, 12, 300, 1120))
    b.append(cell("l3", "Электронная таблица", LANE, 640, 12, 300, 1120))
    b.append(cell("st", "", START, 151, 64, 30, 30))
    b.append(cell("a1", "Собрать дебиты, давления и статусы", BOX, 46, 118, 240, 48))
    b.append(cell("a2", "Подготовить файлы для расчёта", BOX, 46, 196, 240, 48))
    b.append(cell("a3", "Сравнить расчёт с замерами", BOX, 46, 400, 240, 48))
    b.append(cell("d1", "Сходимость достигнута?", DIA, 76, 478, 180, 96))
    b.append(cell("a4", "Подобрать коэффициенты", BOX, 46, 630, 240, 48))
    b.append(cell("p1", "Выполнить физический расчёт", BOX, 358, 280, 240, 48))
    b.append(cell("p2", "Создать прогнозный сценарий", BOX, 358, 860, 240, 48))
    b.append(cell("s1", "Выгрузить факт и расчёт", BOX, 670, 620, 240, 48))
    b.append(cell("s2", "Сопоставить строки и построить графики", BOX, 670, 700, 240, 48))
    b.append(cell("s3", "Найти аномалии визуально", BOX, 670, 780, 240, 48))
    b.append(cell("d2", "Нужен прогноз?", DIA, 700, 858, 180, 90))
    b.append(cell("s4", "Собрать отчёт", BOX, 670, 1000, 240, 48))
    b.append(cell("en", "", END, 775, 1072, 30, 30))
    down = "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"
    LOOP = "rounded=0;html=1;endArrow=block;endFill=1;strokeColor=#000000;strokeWidth=1.3;edgeStyle=none;fontSize=12;fontFamily=Times New Roman;labelBackgroundColor=#ffffff;"
    b.append(edge("e1", FLOW, "st", "a1", extra=down))
    b.append(edge("e2", FLOW, "a1", "a2", extra=down))
    b.append(edge("e3", FLOW, "a2", "p1", extra="exitX=1;exitY=0.5;entryX=0;entryY=0.5;"))
    b.append(edge(
        "e4", LOOP, "p1", "a3",
        points=[(478, 424)],
        extra="exitX=0.5;exitY=1;entryX=1;entryY=0.5;",
    ))
    b.append(edge("e5", FLOW, "a3", "d1", extra=down))
    b.append(edge("e6", FLOW, "d1", "a4", "нет", extra=down))
    b.append(edge(
        "e7", LOOP, "a4", "p1",
        points=[(32, 654), (32, 268), (358, 268)],
        extra="exitX=0;exitY=0.5;entryX=0;entryY=0;",
    ))
    # success crosses the empty middle of the simulator lane
    b.append(edge(
        "e8", FLOW, "d1", "s1", "да",
        points=[(790, 526), (790, 620)],
        extra="exitX=1;exitY=0.5;entryX=0.5;entryY=0;",
    ))
    b.append(edge("e9", FLOW, "s1", "s2", extra=down))
    b.append(edge("e10", FLOW, "s2", "s3", extra=down))
    b.append(edge("e11", FLOW, "s3", "d2", extra=down))
    b.append(edge("e12", FLOW, "d2", "s4", "нет", extra=down))
    b.append(edge("e13", FLOW, "d2", "p2", "да", extra="exitX=0;exitY=0.5;entryX=1;entryY=0.5;"))
    b.append(edge(
        "e14", FLOW, "p2", "s4",
        points=[(478, 1024), (670, 1024)],
        extra="exitX=0.5;exitY=1;entryX=0;entryY=0.5;",
    ))
    b.append(edge("e15", FLOW, "s4", "en", extra=down))
    return page("ASIS", "asis", 960, 1160, "".join(b))


def tobe():
    b = []
    b.append(cell("l1", "Инженер-технолог", LANE, 40, 20, 400, 1180))
    b.append(cell("l2", "АС «ГТМ»", LANE, 460, 20, 460, 1180))
    b.append(cell("st", "", START, 225, 78, 30, 30))
    b.append(cell("a1", "Подготовить ZIP с CSV", BOX, 110, 140, 260, 52))
    b.append(cell("a2", "Посмотреть карту, таблицы и графики", BOX, 90, 980, 300, 52))
    b.append(cell("en", "", END, 225, 1080, 30, 30))

    b.append(cell("s1", "Проверить архив", BOX, 560, 250, 260, 48))
    b.append(cell("d1", "В архиве есть CSV?", DIA, 575, 340, 230, 100))
    b.append(cell("err", "Сообщить: в архиве нет CSV", BOX, 560, 490, 260, 48))
    b.append(cell("ene", "", END, 675, 570, 30, 30))
    b.append(cell("s2", "Сохранить модель", BOX, 560, 490, 260, 48))
    # err and s2 can't share y. Move save lower and error to the right of diamond.
    return "fix"


def tobe_ok():
    b = []
    b.append(cell("l1", "Инженер-технолог", LANE, 30, 16, 390, 1120))
    b.append(cell("l2", "АС «ГТМ»", LANE, 440, 16, 500, 1120))
    b.append(cell("st", "", START, 210, 70, 30, 30))
    b.append(cell("a1", "Подготовить ZIP с CSV", BOX, 95, 140, 260, 50))
    b.append(cell("a2", "Посмотреть карту, таблицы и графики", BOX, 70, 960, 310, 52))
    b.append(cell("en", "", END, 210, 1055, 30, 30))

    b.append(cell("s1", "Проверить архив", BOX, 560, 230, 270, 48))
    b.append(cell("d1", "В архиве есть CSV?", DIA, 580, 320, 230, 96))
    b.append(cell("err", "Сообщить: в архиве нет CSV", BOX, 560, 470, 270, 48))
    b.append(cell("ene", "", END, 680, 550, 30, 30))
    b.append(cell("s2", "Сохранить модель", BOX, 560, 640, 270, 48))
    b.append(cell("s3", "Построить q = kx + b и отметить аномалии", BOX, 530, 730, 330, 52))
    b.append(cell("d2", "Нужен прогноз?", DIA, 605, 820, 180, 90))
    b.append(cell("s4", "Рассчитать методы и выбрать минимум MAE", BOX, 530, 820, 330, 52))
    # conflict d2 and s4 same y. Place forecast method to the right... lane is only 500 wide.
    # Put method box below the yes branch by shifting d2 left and method isn't side by side.
    return "no"


def tobe_final():
    b = []
    # two tall vertical lanes
    b.append(cell("l1", "Инженер-технолог", LANE, 24, 16, 360, 1040))
    b.append(cell("l2", "АС «ГТМ»", LANE, 400, 16, 520, 1040))
    b.append(cell("st", "", START, 189, 68, 30, 30))
    b.append(cell("a1", "Подготовить ZIP с CSV", BOX, 74, 130, 260, 50))
    b.append(cell("a2", "Посмотреть карту, таблицы и графики", BOX, 50, 860, 310, 52))
    b.append(cell("en", "", END, 189, 960, 30, 30))

    b.append(cell("s1", "Проверить архив", BOX, 530, 200, 270, 46))
    b.append(cell("d1", "В архиве есть CSV?", DIA, 545, 280, 240, 100))
    b.append(cell("err", "Сообщить: в архиве нет CSV", BOX, 530, 430, 270, 46))
    b.append(cell("ene", "", END, 650, 510, 30, 30))
    b.append(cell("s2", "Сохранить модель", BOX, 530, 430, 270, 46))
    # err and save cannot overlap. Put error to the right edge of the system lane.
    return page("TOBE", "tobe", 960, 1100, "".join(b))


def build_tobe():
    b = []
    b.append(cell("l1", "Инженер-технолог", LANE, 20, 16, 340, 1080))
    b.append(cell("l2", "АС «ГТМ»", LANE, 376, 16, 560, 1080))
    b.append(cell("st", "", START, 175, 66, 30, 30))
    b.append(cell("u1", "Подготовить ZIP с CSV", BOX, 60, 124, 260, 48))
    b.append(cell("u2", "Посмотреть карту, таблицы и графики", BOX, 36, 900, 308, 50))
    b.append(cell("uen", "", END, 175, 990, 30, 30))

    b.append(cell("c1", "Проверить архив", BOX, 521, 180, 270, 46))
    b.append(cell("d1", "В архиве есть CSV?", DIA, 536, 260, 240, 96))
    # failure sits on the right side of the system lane, success continues down the left-center
    b.append(cell("err", "Сообщить: в архиве нет CSV", BOX, 640, 400, 260, 46))
    b.append(cell("ene", "", END, 755, 470, 30, 30))
    b.append(cell("c2", "Сохранить модель", BOX, 521, 410, 270, 46))
    b.append(cell("c3", "Построить q = kx + b и отметить аномалии", BOX, 486, 500, 340, 50))
    b.append(cell("d2", "Нужен прогноз?", DIA, 566, 590, 180, 90))
    b.append(cell("yes", "Рассчитать методы и выбрать минимум MAE", BOX, 486, 720, 340, 50))
    b.append(cell("c4", "Сформировать отчёт XLSX и PDF", BOX, 506, 810, 300, 48))

    down = "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"
    b.append(edge("e1", FLOW, "st", "u1", extra=down))
    b.append(edge("e2", FLOW, "u1", "c1", extra="exitX=1;exitY=0.5;entryX=0;entryY=0.5;"))
    b.append(edge("e3", FLOW, "c1", "d1", extra=down))
    b.append(edge("e4", FLOW, "d1", "err", "нет", extra="exitX=1;exitY=0.35;entryX=0.5;entryY=0;"))
    b.append(edge("e5", FLOW, "err", "ene", extra=down))
    b.append(edge("e6", FLOW, "d1", "c2", "да", extra=down))
    b.append(edge("e7", FLOW, "c2", "c3", extra=down))
    b.append(edge("e8", FLOW, "c3", "d2", extra=down))
    b.append(edge("e9", FLOW, "d2", "c4", "нет", extra="exitX=0.5;exitY=1;entryX=0.15;entryY=0;"))
    b.append(edge("e10", FLOW, "d2", "yes", "да", extra="exitX=0.5;exitY=1;entryX=0.5;entryY=0;"))
    # нет and да both exit bottom - they will overlap. да should exit right into yes which is BELOW not to the side.
    # Restructure: yes box is to the right, report is below diamond.
    return "bad"


def build_tobe_clean():
    b = []
    b.append(cell("l1", "Инженер-технолог", LANE, 16, 12, 330, 1020))
    b.append(cell("l2", "АС «ГТМ»", LANE, 360, 12, 580, 1020))
    b.append(cell("st", "", START, 166, 62, 30, 30))
    b.append(cell("u1", "Подготовить ZIP с CSV", BOX, 51, 118, 260, 48))
    b.append(cell("u2", "Посмотреть карту, таблицы и графики", BOX, 28, 860, 306, 50))
    b.append(cell("uen", "", END, 166, 950, 30, 30))

    b.append(cell("c1", "Проверить архив", BOX, 515, 160, 270, 46))
    b.append(cell("d1", "В архиве есть CSV?", DIA, 530, 240, 240, 100))
    b.append(cell("err", "Сообщить: в архиве нет CSV", BOX, 650, 390, 260, 46))
    b.append(cell("ene", "", END, 765, 460, 30, 30))
    b.append(cell("c2", "Сохранить модель", BOX, 400, 390, 230, 46))
    b.append(cell("c3", "Построить q = kx + b и отметить аномалии", BOX, 385, 480, 300, 52))
    b.append(cell("d2", "Нужен прогноз?", DIA, 445, 570, 180, 96))
    b.append(cell("yes", "Рассчитать методы и выбрать минимум MAE", BOX, 660, 593, 250, 52))
    b.append(cell("c4", "Сформировать отчёт", BOX, 420, 720, 230, 46))

    down = "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"
    links = [
        ("e1", "", "st", "u1", down),
        ("e2", "", "u1", "c1", "exitX=1;exitY=0.5;entryX=0;entryY=0.5;"),
        ("e3", "", "c1", "d1", down),
        ("e4", "нет", "d1", "err", "exitX=1;exitY=0.5;entryX=0;entryY=0.5;"),
        ("e5", "", "err", "ene", down),
        ("e6", "да", "d1", "c2", "exitX=0;exitY=0.75;entryX=0.5;entryY=0;"),
        ("e7", "", "c2", "c3", down),
        ("e8", "", "c3", "d2", down),
        ("e9", "нет", "d2", "c4", down),
        ("e10", "да", "d2", "yes", "exitX=1;exitY=0.5;entryX=0;entryY=0.5;"),
        ("e12", "", "c4", "u2", "exitX=0;exitY=0.5;entryX=1;entryY=0.5;"),
        ("e13", "", "u2", "uen", down),
    ]
    for cid, val, s, t, extra in links:
        b.append(edge(cid, FLOW, s, t, val, extra=extra))
    b.append(edge(
        "e11", FLOW, "yes", "c4",
        points=[(785, 743), (650, 743)],
        extra="exitX=0.5;exitY=1;entryX=1;entryY=0.5;",
    ))
    return page("TOBE", "tobe", 960, 1060, "".join(b))


def main():
    xml = "<mxfile host=\"app.diagrams.net\">" + asis() + build_tobe_clean() + "</mxfile>"
    OUT.write_text(xml, encoding="utf-8")
    print(OUT)


if __name__ == "__main__":
    main()
