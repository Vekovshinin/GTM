# -*- coding: utf-8 -*-
import importlib.util
from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.shared import Cm, Mm, Pt, RGBColor

spec = importlib.util.spec_from_file_location(
    "ba", r"C:\7semestr\DIPLOM\GTM\reports\_extract\build_analysis.py")
ba = importlib.util.module_from_spec(spec)
spec.loader.exec_module(ba)
spec2 = importlib.util.spec_from_file_location(
    "gl", r"C:\7semestr\DIPLOM\GTM\reports\_extract\glossary_data.py")
gl = importlib.util.module_from_spec(spec2)
spec2.loader.exec_module(gl)

add_text = ba.add_text
add_table = ba.add_table
set_run_font = ba.set_run_font
DOMAIN = r"C:\7semestr\DIPLOM\GTM\reports\Предметная область.docx"
CODE = r"C:\7semestr\DIPLOM\GTM\reports\Код.docx"


def heading(doc, text, level=1, page=False):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER if level == 1 else WD_ALIGN_PARAGRAPH.LEFT
    pf = p.paragraph_format
    pf.space_before = Pt(12 if level == 1 else 8)
    pf.space_after = Pt(6)
    pf.line_spacing = 1.15
    pf.first_line_indent = Cm(0)
    pf.page_break_before = page
    run = p.add_run(text)
    set_run_font(run, size=16 if level == 1 else 14, bold=True)
    return p


def setup(doc):
    normal = doc.styles["Normal"]
    normal.font.name = "Times New Roman"
    normal.font.size = Pt(14)
    normal.font.color.rgb = RGBColor(0, 0, 0)
    section = doc.sections[0]
    section.page_width = Mm(210)
    section.page_height = Mm(297)
    section.left_margin = Mm(30)
    section.right_margin = Mm(15)
    section.top_margin = Mm(20)
    section.bottom_margin = Mm(20)


def strip_glossary(doc):
    body = doc.element.body
    start = None
    for child in list(body):
        if child.tag.endswith("p"):
            text = "".join(node.text or "" for node in child.iter() if node.tag.endswith("t"))
            if text.startswith("13. Понятия"):
                start = child
                break
    if start is None:
        return
    removing = False
    for child in list(body):
        if child is start:
            removing = True
        if removing and not child.tag.endswith("sectPr"):
            body.remove(child)


def append_glossary():
    doc = Document(DOMAIN)
    strip_glossary(doc)
    n = sum(len(rows) for _, rows in gl.GROUPS)
    heading(doc, "13. Понятия", page=True)
    add_text(doc, f"Ниже {n} терминов предметной области этой системы. Определение дано так, как термин работает в программе. Если учебник шире, в таблице оставлена граница кода.")
    add_text(doc, "Один и тот же шифр ГТМ означает две разные вещи: модель месторождения и мероприятие на скважине. Тип объекта «GTM» на карте — третье значение: пункт сбора. Их нельзя подменять.")
    number = 8
    for title, rows in gl.GROUPS:
        number += 1
        heading(doc, title, level=2)
        add_table(
            doc,
            f"Таблица {number} – {title}",
            ["Понятие", "Как пишется в системе", "Определение"],
            rows,
            [4.0, 3.6, 8.9],
            size=9,
        )
    doc.save(DOMAIN)
    print("glossary", n, DOMAIN)


def code_doc():
    doc = Document()
    setup(doc)
    add_text(doc, "КОД СИСТЕМЫ ГТМ", center=True, bold=True, size=16, after=4)
    add_text(doc, "Структура, классы, методы и алгоритмы по фактическому проекту", center=True, after=8)
    add_text(doc, "Платформа — ASP.NET Core Razor Pages, целевой фреймворк net8.0. База — PostgreSQL через Entity Framework Core 8 и Npgsql 8.0.11. Пакет EF Tools 10.0.14 стоит только на время разработки и в работу приложения не входит. Отдельного HTTP API нет: страница вызывает метод сервиса.")

    heading(doc, "1. Состав решения", page=True)
    add_text(doc, "Рабочий проект — каталог GTM/GTM. Рядом лежит тестовый проект GTM.Tests. Миграции схемы лежат в GTM/Migrations и предметных алгоритмов не содержат. Каталог obj — результат сборки, его не описывают как код системы.")
    add_table(
        doc, "Таблица 1 – Папки проекта",
        ["Папка", "Что в ней"],
        [
            ["Program.cs", "Сборка приложения: база, сервисы, cookie-вход, политики ролей, миграция при старте"],
            ["Models", "Сущности базы и справочники кодов: роли, типы мероприятий, флаги качества"],
            ["Data", "AppDbContext: наборы сущностей и связи"],
            ["Services", "Импорт, качество, ретроспектива, пласт, прогноз вызывается из ViewModels, мероприятия, отчёты"],
            ["ViewModels", "Определения параметров, настройки анализа, калькулятор прогноза, результаты линий"],
            ["Options", "Единицы, порог 10 %, горизонт 30 суток, окно среднего 3, каталог App_Data/models"],
            ["Pages", "Экраны Razor: вход, каталог, конструктор, планы, актуализация"],
            ["Migrations", "История схемы PostgreSQL"],
        ],
        [3.5, 13.0],
        size=10,
    )
    add_text(doc, "Библиотеки расчёта и отчёта: CsvHelper разбирает CSV, ClosedXML пишет XLSX, QuestPDF пишет PDF, ScottPlot рисует графики для отчёта. Карта в браузере — Leaflet, графики на странице — Chart.js. Оба подключаются как клиентские скрипты, не как C#-классы.")

    heading(doc, "2. Запуск и доступ", page=True)
    add_text(doc, "Program.cs регистрирует сервисы как Scoped: один экземпляр на запрос. При старте вызывается Database.Migrate и AuthSeed.EnsureAsync. Если PostgreSQL недоступен, исключение пишется в журнал, процесс не падает на этом шаге.")
    add_text(doc, "Вход — cookie на 12 часов со скольжением. Страница входа /account/login, выход /account/logout. Без пользователя открыты только вход, ошибка и политика. Остальные страницы закрыты запасной политикой.")
    add_table(
        doc, "Таблица 2 – Политики",
        ["Политика", "Роли", "Что разрешает"],
        [
            ["Запасная", "любой вошедший", "смотреть страницы"],
            ["CanEdit", "Admin, Engineer", "править модель и конструктор"],
            ["CanEditGeology", "Admin, Engineer, Geologist", "править геологию"],
            ["CanManageStatus", "Admin, Engineer, Manager", "менять статус"],
        ],
        [4.0, 6.0, 6.5],
        size=10,
    )
    add_text(doc, "AuthSeed создаёт учётные записи, если их нет. PasswordHasher считает хеш и проверяет пароль. CurrentUser читает логин, имя и роль из cookie. Отдельной страницы управления пользователями нет.")

    heading(doc, "3. Классы данных", page=True)
    add_text(doc, "Скважина и пласт имеют составной ключ: код плюс идентификатор модели. Замер ссылается на пару модель-скважина и удаляется вместе со скважиной. Задание конструктора не даёт удалить модель, пока задание есть. Запуск анализа удаляется вместе с заданием. У мероприятия ссылка на задание обнуляется, ссылка на модель обязательна.")
    add_table(
        doc, "Таблица 3 – Сущности",
        ["Класс", "Ключевые поля", "Смысл"],
        [
            ["GtmModel", "Name, FieldName, AsOfDate, ArchivePath, Status", "загруженная модель"],
            ["Well", "Id, ModelId, WellType, FundStatus, PlastId, координаты, простой", "скважина или пункт сбора"],
            ["Plast", "Id, ModelId, давления, пористость, проницаемость, запасы, источники", "пласт"],
            ["Measurement", "Date, WellId, четыре дебита, BHP, WHP, Temperature, QualityFlags", "замер"],
            ["PlastMeasurement", "Date, давление, остатки, накопленное, КИН, КИГ, WaterCut", "сутки пласта"],
            ["PvtProperty", "OilDensity, GasDensity, Bo, Bg, Rs", "флюид модели"],
            ["ModelFile", "Name, Category, StoragePath, SizeBytes", "файл из архива"],
            ["ConstructorJob", "ModelId, AsOfDate, Status, AnalysisSettingsJson", "сессия анализа"],
            ["AnalysisRun", "Kind, Target, период, HorizonDays, ResultJson", "сохранённый расчёт"],
            ["GtmIntervention", "Type, Status, приросты, EffectDecayDays, WellId, PlastId", "мероприятие"],
            ["InterventionProgram", "Name, ModelId, Status", "список мероприятий"],
            ["FieldReport", "Scope, период, HorizonDays, флаги состава", "настройки отчёта"],
            ["AppUser", "Login, PasswordHash, Role, IsActive", "учётная запись"],
        ],
        [3.6, 7.2, 5.7],
        size=9,
    )
    add_text(doc, "Справочники кодов, не отдельные таблицы: AppRoles, WellFundStatuses, MeasurementQualityFlags, DataProvenance, AnalysisRunKinds, ReportScopes, GtmInterventionTypes, GtmInterventionStatuses. Строки CSV читают HistoryCsvRow, WellCsvRow и PlastCsvRow. Необязательный PlastID у скважины помечен Optional.")

    heading(doc, "4. Импорт", page=True)
    add_text(doc, "ModelImportService.ImportAsync принимает файл, имя модели, необязательные месторождение, группу, дату и комментарий. Пустой файл и пустое имя отклоняются сразу. Дальше открывается транзакция, архив распаковывается во временный каталог, ищутся все *.csv.")
    add_text(doc, "Если CSV нет, метод возвращает «В архиве нет CSV-файлов.» и не фиксирует транзакцию. Если CSV есть, создаётся GtmModel, архив и файлы копируются в App_Data/models/{id}, затем по порядку читаются plasts.csv, wells_topology.csv, history.csv и необязательный pvt.csv. Разделитель определяется по первой строке: где больше точек с запятой, там точка с запятой, иначе запятая. Строка истории с неизвестным WellID пропускается. После записи дата актуальности при необходимости ставится по максимуму истории, транзакция фиксируется.")
    add_text(doc, "ResolveAbsolutePath проверяет, что относительный путь не выходит за каталог приложения. Categorize относит файл к PVT, скважинам, пластам, истории или прочему по имени.")

    heading(doc, "5. Качество данных", page=True)
    add_text(doc, "DataQualityService.AnalyzeModelAsync группирует замеры по скважине. Совпадение календарных дат даёт Duplicate. Разрыв больше суток даёт Gap. Если точек не меньше пяти, по дебиту нефти считается среднее и стандартное отклонение; |z| > 3 даёт Outlier. ApplyFlagsAsync записывает найденные признаки в QualityFlags и сохраняет уже стоящий Manual.")

    heading(doc, "6. Ретроспектива", page=True)
    add_text(doc, "RetrospectiveAnalysisService читает замеры скважины и вызывает калькулятор. AnalyzeAsync с одной датой строит окно 30 суток. Вторая перегрузка принимает явные границы. GetWellsAsync возвращает скважины, у которых есть положительный дебит нефти. GetMeasurementSpanAsync и GetLatestMeasurementDateAsync дают границы ряда.")
    add_text(doc, "RetrospectiveCalculator.CreateWindow нормализует даты. Calculate и CalculateFromFacts строят линию по каждому параметру. Fit — общий МНК: k = Σ(x−x̄)(y−ȳ) / Σ(x−x̄)², b = ȳ − k·x̄. Нужны минимум два дня. День без факта аномалию не получает. Относительное отклонение округляется до сотых. Аномалия — модуль отклонения строго больше порога.")
    add_text(doc, "HistoryBaseline.Apply заменяет прямую, если в настройках выбран другой способ. smooth обновляет уровень с α = 0,35 и на день кладёт уровень до учёта факта. arps_hist строит экспоненту по логарифму положительных фактов. linear оставляет результат калькулятора как есть.")
    add_text(doc, "AnalysisSettings хранит способ ретроспективы, список методов прогноза, параметры, горизонт, окно среднего, порог и предельный темп. Parse и ToJson читают это из поля задания.")

    heading(doc, "7. Пласт, PVT и закачка", page=True)
    add_text(doc, "PlastHistoryService.EnsureHistoryAsync достраивает суточную историю пласта из замеров скважин. AnalyzeAsync считает ретроспективу уже по параметрам пласта. EstimateLifeAsync оценивает, на сколько суток хватит остатка при текущем дебите. GetPlastOptionsAsync, GetSpanAsync, GetPlastAsync и GetMeasurementsAsync — чтение для экрана.")
    add_text(doc, "Обводнённость суток пласта: 100 · сумма воды / сумма жидкости. КИН и КИГ — накопленное к начальным запасам. Давление на дату — смесь среднего забойного давления и падения от выработанности, если забойное больше 1 атм. Пустые поля паспорта заполняются допущениями и помечаются источником Assumption.")
    add_text(doc, "PvtService.GetAsync берёт последнюю запись PVT модели. OilTonsToCubicMeters делит тонны на плотность, OilCubicMetersToTons умножает. При пустой плотности берётся 0,85 т/м³. StatusLabel пишет, загружен ли PVT.")
    add_text(doc, "InjectionAnalyticsService.AnalyzeAsync за последние 7 суток делит скважины на закачку и добычу. Закачка — тип с Inj, точный INJ или статус фонда ППД. Компенсация — сумма приёмки к сумме дебита жидкости. Обводнённость добычи — вода к жидкости.")

    heading(doc, "8. Прогноз", page=True)
    add_text(doc, "Сам расчёт лежит в ForecastCalculator.Build в файле ViewModels/ForecastResult.cs. Туда передаются дни ретроспективы, ключ параметра, наклон и свободный член прямой, конец периода, горизонт, окно среднего, список методов, предельный темп и необязательный ReservoirContext.")
    add_text(doc, "Горизонт зажимается в 1…365, окно среднего в 2…60, предельный темп в 1…50 % в год. Пустой список методов заменяется на arps_mod. Ключ arps приводится к arps_exp. По каждому методу строится подгонка истории и будущие точки. MAE считается по истории. Для дебитов прогноз привязывается к последнему факту, если старт выпал из коридора 55…170 %. В выбор лучшего попадают только методы, которые не обрывают последний замер. Победитель — минимальный MAE.")
    add_table(
        doc, "Таблица 4 – Ветки ForecastCalculator",
        ["Ключ", "Метод класса", "Правило"],
        [
            ["base", "FromBase", "продолжение прямой ретроспективы, не ниже 0"],
            ["ma", "FromMovingAverage", "константа по последним N фактам"],
            ["trend", "FromTrend", "новая прямая МНК по времени"],
            ["arps_exp", "FromArpsExponential", "МНК по ln q, полосы сдвигом темпа"],
            ["arps_hyp", "FromArpsHyperbolic", "перебор b от 0,1 до 2 и темпа D"],
            ["arps_harm", "FromArpsHarmonic", "b = 1, перебор D"],
            ["arps_mod", "FromModifiedArps", "гипербола до Dmin, затем экспонента"],
            ["duong", "FromDuong", "перебор m, нужно минимум 5 положительных точек"],
            ["fetkovich", "FromTypeCurve", "типовая кривая через FetkovichBlasingame"],
            ["blasingame", "FromTypeCurve", "нормированный дебит через тот же класс"],
        ],
        [2.6, 4.4, 9.5],
        size=10,
    )
    add_text(doc, "FetkovichBlasingame.Estimate собирает контекст пласта: забойное из замеров, иначе из устьевого и глубины, иначе 0,6 начального давления. Проницаемость и скин оцениваются, если их не загрузили. Fetkovich и Blasingame возвращают TypeCurveSeries: история, будущее, формула и суточный темп.")
    add_text(doc, "ForecastPlanAdjuster.Apply накладывает на прогноз затухающий эффект мероприятий и возвращает пакет вместе со строками BatchCalcRow для нескольких объектов. ForecastMethods хранит имена, описания и признак рекомендуемого метода.")

    heading(doc, "9. Мероприятия", page=True)
    add_text(doc, "GtmCandidateService.RankAsync отбирает добывающие скважины с не меньше чем десятью замерами, сравнивает два соседних куска ряда и считает балл. GtmRecommendation.Apply пишет тип, прирост, срок 180 суток и текст причины. Первое сработавшее условие побеждает: газовая скважина, затем останов или очень низкий дебит, затем рост обводнённости, затем заметное падение при живом дебите, иначе ОПЗ. ГС и ППД из автовыбора исключены.")
    add_text(doc, "GtmEconomics.CostRub и PaybackDays дают учебную стоимость и срок окупаемости. GtmEffectService.EvaluateAsync строит базу экспонентой по истории нефти и добавляет прирост · e^(−i / T) с даты выполнения или плановой даты. Дополнительная добыча — сумма разностей.")

    heading(doc, "10. Отчёты", page=True)
    add_text(doc, "FieldReportBuilder.BuildAsync собирает ReportBulletin: строки скважин, обводнённость, включённые блоки. ReportInsightBuilder.Build пишет текстовые выводы по линиям, аномалиям, обводнённости и запасам. ReportChartFactory.Build делает изображения графиков для вставки в файл. ReportExportService.BuildExcel собирает книгу, BuildPdf — альбомный лист. ActualizationReportData — вход обоих методов: имена, период, линии, выводы.")
    add_text(doc, "KpiTone не считает показатели. Он выбирает цвет карточки: чем меньше лучше для аномалий, MAE и обводнённости, чем больше лучше для дебита и коэффициента эксплуатации.")

    heading(doc, "11. Страницы", page=True)
    add_table(
        doc, "Таблица 5 – Экраны",
        ["Адрес", "Класс", "Назначение"],
        [
            ["/account/login", "LoginModel", "вход"],
            ["/account/logout", "LogoutModel", "выход"],
            ["/", "IndexModel", "дашборд: сводка, карта, обводнённость"],
            ["/models", "Models/IndexModel", "каталог моделей"],
            ["/models/create", "CreateModel", "загрузка ZIP"],
            ["/models/details, edit", "DetailsModel, EditModel", "карточка и правка модели"],
            ["/constructor", "Constructor/IndexModel", "список заданий"],
            ["/constructor/create, edit", "CreateModel, EditModel", "задание"],
            ["/constructor/{id}", "WorkspaceModel", "данные, ретроспектива, прогноз, отчёт"],
            ["/constructor/.../settings", "SettingsModel", "порог, методы, горизонт"],
            ["/constructor/.../interventions", "InterventionsModel", "мероприятия задания"],
            ["well edit, measurement edit", "WellEditModel, MeasurementEditModel", "правка скважины и замера"],
            ["/plans", "Plans/IndexModel, CreateModel, DetailsModel", "программы мероприятий"],
            ["/actualization", "Actualization/IndexModel", "актуализация и отчёт"],
            ["/gss, /retro, /data", "GssModel, RetroModel, DataModel", "старые адреса: переход в последнее задание"],
            ["/upload", "Upload/IndexModel", "переход на создание модели"],
        ],
        [4.6, 5.4, 6.5],
        size=9,
    )
    add_text(doc, "WorkspaceModel держит шаги данных, ретроспективы, прогноза и отчёта и режимы карты, качества и закачки. Карта ГСС рисуется в браузере: типы UKPG, GTM и GCP становятся хабами, тип с INJ или «НАГН» — закачкой, остальные — скважинами. Линия идёт к ближайшему хабу.")

    heading(doc, "12. Чего в коде нет", page=True)
    add_text(doc, "Нет чтения бинарников Petex и нет класса, который генерирует CSV из этих файлов. Нет отдельного REST-контроллера. Нет страницы управления пользователями: записи создаёт только начальное заполнение. Нет Dockerfile. Пакет EF Tools новее среды выполнения, но на алгоритм это не влияет: запросы идут через EF Core 8.")
    add_text(doc, "Тесты лежат в GTM.Tests и покрывают калькуляторы прогноза, ретроспективы и наложение плана. Они не заменяют загрузку архива и не проверяют карту.")

    doc.save(CODE)
    print(CODE)


if __name__ == "__main__":
    append_glossary()
    code_doc()
