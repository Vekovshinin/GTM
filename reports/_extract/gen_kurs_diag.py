# -*- coding: utf-8 -*-
"""Clean UML diagrams for the course-work report: no crossing lines."""
from pathlib import Path

OUT = Path(r"C:\7semestr\DIPLOM\GTM\reports\_extract\kurs_diagrams2.drawio")

ELL = "ellipse;whiteSpace=wrap;html=1;fillColor=#ffffff;strokeColor=#000000;strokeWidth=1.5;fontSize=13;fontFamily=Times New Roman;spacing=4;"
ACT = "shape=umlActor;verticalLabelPosition=bottom;verticalAlign=top;html=1;outlineConnect=0;fillColor=#ffffff;strokeColor=#000000;fontSize=13;fontFamily=Times New Roman;"
BOX = "rounded=1;whiteSpace=wrap;html=1;arcSize=12;fillColor=#ffffff;strokeColor=#000000;fontSize=13;fontFamily=Times New Roman;"
DIA = "rhombus;whiteSpace=wrap;html=1;fillColor=#ffffff;strokeColor=#000000;fontSize=13;fontFamily=Times New Roman;"
FLOW = "endArrow=block;endFill=1;html=1;strokeColor=#000000;strokeWidth=1.25;fontSize=12;fontFamily=Times New Roman;labelBackgroundColor=#ffffff;edgeStyle=orthogonalEdgeStyle;rounded=0;"
START = "ellipse;html=1;shape=startState;fillColor=#000000;strokeColor=#000000;"
END = "ellipse;html=1;shape=endState;fillColor=#000000;strokeColor=#000000;"
PART = "rounded=0;whiteSpace=wrap;html=1;fillColor=#ffffff;strokeColor=#000000;fontSize=13;fontStyle=1;fontFamily=Times New Roman;"
MSG = "endArrow=block;endFill=1;html=1;strokeColor=#000000;strokeWidth=1.25;fontSize=12;fontFamily=Times New Roman;labelBackgroundColor=#ffffff;"
RET = "endArrow=open;dashed=1;html=1;strokeColor=#000000;strokeWidth=1.25;fontSize=12;fontFamily=Times New Roman;labelBackgroundColor=#ffffff;"
LIFE = "endArrow=none;dashed=1;html=1;strokeColor=#000000;strokeWidth=1.25;"
ASSOC = "endArrow=none;html=1;strokeColor=#000000;strokeWidth=1.25;fontSize=12;fontFamily=Times New Roman;edgeStyle=none;rounded=0;"
INCL = "endArrow=open;endFill=0;dashed=1;dashPattern=8 4;html=1;strokeColor=#000000;strokeWidth=1.25;fontSize=11;fontFamily=Times New Roman;fontStyle=2;labelBackgroundColor=#ffffff;edgeStyle=orthogonalEdgeStyle;rounded=0;"


def cell(cid, value, style, x, y, w, h):
    return (
        f'<mxCell id="{cid}" value="{value}" style="{style}" vertex="1" parent="1">'
        f'<mxGeometry x="{x}" y="{y}" width="{w}" height="{h}" as="geometry"/></mxCell>'
    )


def edge(cid, style, x1, y1, x2, y2, value="", points=None):
    pts = ""
    if points:
        body = "".join(f'<mxPoint x="{x}" y="{y}"/>' for x, y in points)
        pts = f'<Array as="points">{body}</Array>'
    val = f' value="{value}"' if value else ""
    return (
        f'<mxCell id="{cid}"{val} style="{style}" edge="1" parent="1">'
        f'<mxGeometry relative="1" as="geometry">'
        f'<mxPoint x="{x1}" y="{y1}" as="sourcePoint"/>'
        f'<mxPoint x="{x2}" y="{y2}" as="targetPoint"/>'
        f"{pts}</mxGeometry></mxCell>"
    )


def linked(cid, value, style, source, target, extra=""):
    return (
        f'<mxCell id="{cid}" value="{value}" style="{style}{extra}" edge="1" parent="1" source="{source}" target="{target}">'
        f'<mxGeometry relative="1" as="geometry"/></mxCell>'
    )


def page(name, pid, w, h, body):
    return (
        f'<diagram name="{name}" id="{pid}">'
        f'<mxGraphModel dx="{w}" dy="{h}" grid="0" page="1" pageWidth="{w}" pageHeight="{h}">'
        f"<root><mxCell id=\"0\"/><mxCell id=\"1\" parent=\"0\"/>{body}</root>"
        f"</mxGraphModel></diagram>"
    )


def ucd():
    b = []
    b.append(cell(
        "frame", "АС «ГТМ»",
        "shape=umlFrame;whiteSpace=wrap;html=1;width=150;height=26;boundedLbl=1;verticalAlign=top;align=center;"
        "fontStyle=1;fontSize=16;fontFamily=Times New Roman;strokeColor=#000000;strokeWidth=1.5;fillColor=#ffffff;",
        250, 10, 820, 1080,
    ))
    # left column of use cases, top to bottom, no vertical overlap
    left = [
        ("uc_dash", "Просмотреть дашборд", 80),
        ("uc_load", "Загрузить данные месторождения", 165),
        ("uc_cat", "Управлять каталогом моделей", 270),
        ("uc_auth", "Авторизоваться", 365),
        ("uc_cons", "Управлять конструктором", 460),
        ("uc_fore", "Построить прогноз", 565),
        ("uc_gtm", "Управлять мероприятиями ГТМ", 670),
        ("uc_rep", "Сформировать отчёт", 850),
    ]
    for cid, title, y in left:
        b.append(cell(cid, title, ELL, 320, y, 250, 56))
    b.append(cell("uc_retro", "Построить ретроспективу", ELL, 730, 460, 250, 56))
    b.append(cell("uc_anom", "Выявить аномалии", ELL, 730, 590, 250, 56))
    b.append(cell("uc_user", "Управлять пользователями", ELL, 730, 960, 250, 56))

    b.append(cell("a_geo", "Геолог", ACT, 70, 110, 40, 70))
    b.append(cell("a_eng", "Инженер-технолог", ACT, 40, 470, 40, 70))
    b.append(cell("a_ruk", "Руководитель", ACT, 55, 830, 40, 70))
    b.append(cell("a_adm", "Администратор", ACT, 1120, 950, 40, 70))

    # straight associations: each actor's lines stay in its own vertical band
    # geologist -> dashboard, upload (centers ~ y 108 and 193)
    b.append(edge("g1", ASSOC, 110, 145, 320, 108))
    b.append(edge("g2", ASSOC, 110, 155, 320, 193))
    # engineer -> catalog, auth, constructor, forecast, interventions, report
    # source x=80 (right of actor), targets left edge x=320
    eng_targets = [298, 393, 488, 593, 698, 878]
    for i, y2 in enumerate(eng_targets, 1):
        b.append(edge(f"e{i}", ASSOC, 90, 505, 320, y2))
    # manager -> report, below the engineer line
    b.append(edge("r1", ASSOC, 95, 865, 320, 900))
    # admin -> users, horizontal, nothing else in this band
    b.append(edge("d1", ASSOC, 1120, 985, 980, 988))

    # includes stay in the gutter to the right of the left column (x=600)
    # catalog -> upload
    b.append(edge("i1", INCL, 570, 298, 570, 193, points=[(620, 298), (620, 193)]))
    b.append(edge("i2", INCL, 570, 488, 730, 488))
    b.append(edge("i3", INCL, 855, 516, 855, 590))
    b.append(edge("i4", INCL, 520, 516, 520, 565))
    b.append(edge("i5", INCL, 570, 500, 570, 878, points=[(650, 500), (650, 878)]))
    lab = "text;html=1;strokeColor=none;fillColor=#ffffff;fontSize=11;fontFamily=Times New Roman;fontStyle=2;align=center;"
    b.append(cell("t1", "«include»", lab, 625, 230, 72, 18))
    b.append(cell("t2", "«include»", lab, 600, 458, 72, 18))
    b.append(cell("t3", "«include»", lab, 870, 540, 72, 18))
    b.append(cell("t4", "«include»", lab, 430, 528, 72, 18))
    b.append(cell("t5", "«include»", lab, 655, 700, 72, 18))
    return page("UCD", "ucd", 1240, 1140, "".join(b))


def sequence(name, pid, heads, messages, height=760):
    """heads: list of (id, title, x, width). messages: (y, src_id, dst_id, text, ret)."""
    b = []
    centers = {}
    for hid, title, x, w in heads:
        b.append(cell(hid, title, PART, x, 30, w, 46))
        cx = x + w / 2
        centers[hid] = cx
        b.append(edge(hid + "L", LIFE, cx, 76, cx, height - 30))
    for i, (y, src, dst, text, ret) in enumerate(messages, 1):
        style = RET if ret else MSG
        x1, x2 = centers[src], centers[dst]
        b.append(edge(f"m{i}", style, x1, y, x2, y, text))
    return page(name, pid, 1200, height, "".join(b))


def activity(name, pid, steps, height=980):
    """steps: list of dicts kind start/action/decision/end and links handled separately.
    Simpler dedicated builders below.
    """
    return ""


def act_import():
    b = []
    b.append(cell("st", "", START, 300, 20, 30, 30))
    b.append(cell("a1", "Подготовить ZIP с CSV", BOX, 195, 80, 240, 52))
    b.append(cell("a2", "Передать архив и имя модели", BOX, 185, 165, 260, 52))
    b.append(cell("d", "В архиве есть CSV?", DIA, 210, 250, 210, 110))
    b.append(cell("a3", "Разобрать пласты, скважины и историю", BOX, 160, 400, 310, 52))
    b.append(cell("a4", "Сохранить модель в транзакции", BOX, 175, 490, 280, 52))
    b.append(cell("a5", "Сообщить, что модель загружена", BOX, 170, 580, 290, 52))
    b.append(cell("en", "", END, 300, 670, 30, 30))
    b.append(cell("err", "Сообщить: в архиве нет CSV", BOX, 500, 275, 250, 52))
    b.append(cell("ene", "", END, 610, 370, 30, 30))
    pairs = [("st", "a1"), ("a1", "a2"), ("a2", "d"), ("d", "a3"), ("a3", "a4"), ("a4", "a5"), ("a5", "en")]
    for i, (s, t) in enumerate(pairs, 1):
        b.append(linked(f"f{i}", "", FLOW, s, t, "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"))
    b.append(linked("fd", "да", FLOW, "d", "a3", "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"))
    # the loop above already linked d->a3 without label; remove duplicate by not including d in pairs
    return "fix"


def build_import():
    b = []
    b.append(cell("st", "", START, 305, 16, 30, 30))
    b.append(cell("a1", "Подготовить ZIP с CSV", BOX, 200, 70, 240, 50))
    b.append(cell("a2", "Передать архив и имя модели", BOX, 185, 150, 270, 50))
    b.append(cell("d", "В архиве есть CSV?", DIA, 215, 230, 210, 100))
    b.append(cell("a3", "Разобрать пласты, скважины и историю", BOX, 165, 370, 310, 52))
    b.append(cell("a4", "Сохранить модель в транзакции", BOX, 180, 455, 280, 50))
    b.append(cell("a5", "Сообщить, что модель загружена", BOX, 175, 540, 290, 50))
    b.append(cell("en", "", END, 305, 620, 30, 30))
    b.append(cell("err", "Сообщить: в архиве нет CSV", BOX, 520, 255, 240, 50))
    b.append(cell("ene", "", END, 625, 340, 30, 30))
    links = [
        ("f1", "", "st", "a1"),
        ("f2", "", "a1", "a2"),
        ("f3", "", "a2", "d"),
        ("f4", "да", "d", "a3"),
        ("f5", "", "a3", "a4"),
        ("f6", "", "a4", "a5"),
        ("f7", "", "a5", "en"),
        ("f8", "нет", "d", "err"),
        ("f9", "", "err", "ene"),
    ]
    for cid, val, s, t in links:
        extra = "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"
        if cid == "f8":
            extra = "exitX=1;exitY=0.5;entryX=0;entryY=0.5;"
        b.append(linked(cid, val, FLOW, s, t, extra))
    return page("ActImport", "aim", 860, 700, "".join(b))


def build_retro():
    b = []
    b.append(cell("st", "", START, 305, 16, 30, 30))
    b.append(cell("a1", "Выбрать скважину и период", BOX, 185, 70, 270, 50))
    b.append(cell("a2", "Прочитать замеры за период", BOX, 185, 150, 270, 50))
    b.append(cell("a3", "Построить линию q = kx + b", BOX, 185, 230, 270, 50))
    b.append(cell("d", "Модуль отклонения больше 10 %?", DIA, 175, 310, 290, 120))
    b.append(cell("yes", "Отметить день как аномалию", BOX, 520, 345, 250, 50))
    b.append(cell("no", "Оставить день без флага", BOX, 195, 470, 250, 50))
    b.append(cell("a4", "Показать таблицу и график", BOX, 185, 560, 270, 50))
    b.append(cell("en", "", END, 305, 645, 30, 30))
    links = [
        ("f1", "", "st", "a1", "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"),
        ("f2", "", "a1", "a2", "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"),
        ("f3", "", "a2", "a3", "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"),
        ("f4", "", "a3", "d", "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"),
        ("f5", "да", "d", "yes", "exitX=1;exitY=0.5;entryX=0;entryY=0.5;"),
        ("f6", "нет", "d", "no", "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"),
        ("f7", "", "no", "a4", "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"),
        ("f8", "", "a4", "en", "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"),
    ]
    for cid, val, s, t, extra in links:
        b.append(linked(cid, val, FLOW, s, t, extra))
    # yes-box drops to the right side of a4, does not cross the "нет" arrow
    b.append(edge(
        "f9", FLOW, 645, 395, 455, 585,
        points=[(770, 395), (770, 585)],
    ))
    return page("ActRetro", "art", 860, 720, "".join(b))


def build_forecast():
    b = []
    b.append(cell("st", "", START, 305, 16, 30, 30))
    b.append(cell("a1", "Выбрать параметр, горизонт и методы", BOX, 155, 70, 330, 50))
    b.append(cell("a2", "Подогнать методы на истории", BOX, 185, 150, 270, 50))
    b.append(cell("a3", "Посчитать MAE каждого метода", BOX, 175, 230, 290, 50))
    b.append(cell("a4", "Выбрать метод с минимальной MAE", BOX, 165, 310, 310, 50))
    b.append(cell("d", "Метод Арпса?", DIA, 230, 390, 180, 100))
    b.append(cell("yes", "Построить полосы P10, P50 и P90", BOX, 500, 415, 270, 50))
    b.append(cell("a5", "Показать график факта и прогноза", BOX, 155, 540, 330, 50))
    b.append(cell("en", "", END, 305, 625, 30, 30))
    links = [
        ("f1", "", "st", "a1", "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"),
        ("f2", "", "a1", "a2", "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"),
        ("f3", "", "a2", "a3", "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"),
        ("f4", "", "a3", "a4", "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"),
        ("f5", "", "a4", "d", "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"),
        ("f6", "нет", "d", "a5", "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"),
        ("f7", "да", "d", "yes", "exitX=1;exitY=0.5;entryX=0;entryY=0.5;"),
        ("f8", "", "a5", "en", "exitX=0.5;exitY=1;entryX=0.5;entryY=0;"),
    ]
    for cid, val, s, t, extra in links:
        b.append(linked(cid, val, FLOW, s, t, extra))
    b.append(edge(
        "f9", FLOW, 635, 465, 485, 565,
        points=[(820, 465), (820, 565)],
    ))
    return page("ActForecast", "afo", 900, 700, "".join(b))


def main():
    heads_imp = [
        ("p1", "Инженер", 40, 150),
        ("p2", "Страница загрузки", 280, 190),
        ("p3", "ModelImportService", 540, 210),
        ("p4", "PostgreSQL", 860, 160),
    ]
    msg_imp = [
        (150, "p1", "p2", "ZIP и имя модели", False),
        (240, "p2", "p3", "ImportAsync", False),
        (330, "p3", "p4", "сохранить пласты, скважины и историю", False),
        (430, "p4", "p3", "транзакция зафиксирована", True),
        (520, "p3", "p2", "ModelImportResult", True),
        (610, "p2", "p1", "сообщение о результате", True),
    ]
    heads_retro = [
        ("p1", "Инженер", 30, 150),
        ("p2", "Страница ретроспективы", 250, 230),
        ("p3", "RetrospectiveAnalysisService", 540, 270),
        ("p4", "PostgreSQL", 880, 150),
    ]
    msg_retro = [
        (150, "p1", "p2", "скважина и период", False),
        (250, "p2", "p3", "AnalyzeAsync", False),
        (350, "p3", "p4", "замеры за период", False),
        (450, "p4", "p3", "список замеров", True),
        (550, "p3", "p2", "линия q = kx + b и аномалии", True),
        (650, "p2", "p1", "таблица и график", True),
    ]
    heads_fore = [
        ("p1", "Инженер", 60, 170),
        ("p2", "Страница прогноза", 400, 210),
        ("p3", "ForecastCalculator", 790, 220),
    ]
    msg_fore = [
        (160, "p1", "p2", "параметр, горизонт и методы", False),
        (280, "p2", "p3", "факты выбранного параметра", False),
        (420, "p3", "p2", "MAE методов и точки горизонта", True),
        (560, "p2", "p1", "график факта и прогноза", True),
    ]
    xml = (
        '<mxfile host="app.diagrams.net">'
        + ucd()
        + sequence("SeqImport", "si", heads_imp, msg_imp, 720)
        + sequence("SeqRetro", "sr", heads_retro, msg_retro, 760)
        + sequence("SeqForecast", "sf", heads_fore, msg_fore, 680)
        + build_import()
        + build_retro()
        + build_forecast()
        + "</mxfile>"
    )
    OUT.write_text(xml, encoding="utf-8")
    print(OUT)


if __name__ == "__main__":
    main()
