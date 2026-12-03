# -*- coding: utf-8 -*-
from pathlib import Path

p = Path(r"C:\7semestr\DIPLOM\GTM\reports\_extract\kurs_main.py")
t = p.read_text(encoding="utf-8")
pairs = [
    ('    page_break(doc)\n    add_text(doc, "ВВЕДЕНИЕ", center=True, bold=True, after=8)',
     '    h1(doc, "ВВЕДЕНИЕ")'),
    ('    add_text(doc, "1 АНАЛИЗ ПРЕДМЕТНОЙ ОБЛАСТИ И ПОСТАНОВКА ЗАДАЧИ", center=True, bold=True, before=14, after=8)',
     '    h1(doc, "1 АНАЛИЗ ПРЕДМЕТНОЙ ОБЛАСТИ И ПОСТАНОВКА ЗАДАЧИ")'),
    ('    add_text(doc, "1.1 Характеристика предметной области", left=True, bold=True, before=6, after=6)',
     '    h2(doc, "1.1 Характеристика предметной области")'),
    ('    add_text(doc, "1.2 Постановка задачи проектирования", left=True, bold=True, before=10, after=6)',
     '    h2(doc, "1.2 Постановка задачи проектирования")'),
    ('    add_text(doc, "2 СРАВНИТЕЛЬНЫЙ АНАЛИЗ ТЕХНОЛОГИЙ И МОДЕЛЕЙ ПРОЕКТИРОВАНИЯ ПРОГРАММНОГО ПРОДУКТА", center=True, bold=True, before=14, after=8)',
     '    h1(doc, "2 СРАВНИТЕЛЬНЫЙ АНАЛИЗ ТЕХНОЛОГИЙ И МОДЕЛЕЙ ПРОЕКТИРОВАНИЯ ПРОГРАММНОГО ПРОДУКТА")'),
    ('    add_text(doc, "2.1 Сравнительный анализ моделей жизненного цикла программного продукта", left=True, bold=True, before=6, after=6)',
     '    h2(doc, "2.1 Сравнительный анализ моделей жизненного цикла программного продукта")'),
    ('    add_text(doc, "2.2 Сравнительный анализ нотаций и технологий моделирования архитектуры", left=True, bold=True, before=10, after=6)',
     '    h2(doc, "2.2 Сравнительный анализ нотаций и технологий моделирования архитектуры")'),
    ('    add_text(doc, "2.3 Сравнительный анализ технологий реализации", left=True, bold=True, before=10, after=6)',
     '    h2(doc, "2.3 Сравнительный анализ технологий реализации")'),
    ('    add_text(doc, "2.3.1 Хранение данных", left=True, bold=True, before=6, after=4)',
     '    h3(doc, "2.3.1 Хранение данных")'),
    ('    add_text(doc, "2.3.2 Интерфейс и доступ к расчёту", left=True, bold=True, before=8, after=4)',
     '    h3(doc, "2.3.2 Интерфейс и доступ к расчёту")'),
    ('    add_text(doc, "3 ПРОЕКТИРОВАНИЕ АРХИТЕКТУРЫ ПРОГРАММНОГО ПРОДУКТА", center=True, bold=True, before=14, after=8)',
     '    h1(doc, "3 ПРОЕКТИРОВАНИЕ АРХИТЕКТУРЫ ПРОГРАММНОГО ПРОДУКТА")'),
    ('    add_text(doc, "3.1 Диаграмма прецедентов использования", left=True, bold=True, before=6, after=6)',
     '    h2(doc, "3.1 Диаграмма прецедентов использования")'),
    ('    add_text(doc, "3.1.1 Сценарий: построить ретроспективу", left=True, bold=True, before=8, after=4)',
     '    h3(doc, "3.1.1 Сценарий: построить ретроспективу")'),
    ('    add_text(doc, "3.2 Модель данных", left=True, bold=True, before=10, after=6)',
     '    h2(doc, "3.2 Модель данных")'),
    ('    add_text(doc, "3.3 Компонентная архитектура", left=True, bold=True, before=10, after=6)',
     '    h2(doc, "3.3 Компонентная архитектура")'),
    ('    add_text(doc, "4 ТЕХНОЛОГИЯ РАЗРАБОТКИ ПРОГРАММНОГО ПРОДУКТА", center=True, bold=True, before=14, after=8)',
     '    h1(doc, "4 ТЕХНОЛОГИЯ РАЗРАБОТКИ ПРОГРАММНОГО ПРОДУКТА")'),
    ('    add_text(doc, "4.1 Сценарии взаимодействия компонентов во времени", left=True, bold=True, before=6, after=6)',
     '    h2(doc, "4.1 Сценарии взаимодействия компонентов во времени")'),
    ('    add_text(doc, "4.1.1 Загрузка архива", left=True, bold=True, before=4, after=4)',
     '    h3(doc, "4.1.1 Загрузка архива")'),
    ('    add_text(doc, "4.1.2 Ретроспектива и аномалии", left=True, bold=True, before=6, after=4)',
     '    h3(doc, "4.1.2 Ретроспектива и аномалии")'),
    ('    add_text(doc, "4.1.3 Прогноз", left=True, bold=True, before=6, after=4)',
     '    h3(doc, "4.1.3 Прогноз")'),
    ('    add_text(doc, "4.2 Программные интерфейсы взаимодействия компонентов", left=True, bold=True, before=8, after=6)',
     '    h2(doc, "4.2 Программные интерфейсы взаимодействия компонентов")'),
    ('    add_text(doc, "4.3 Технология разработки и контроль качества программного продукта", left=True, bold=True, before=8, after=6)',
     '    h2(doc, "4.3 Технология разработки и контроль качества программного продукта")'),
    ('    add_text(doc, "5 ЭКСПЕРИМЕНТАЛЬНАЯ ПРОВЕРКА РАБОТОСПОСОБНОСТИ", center=True, bold=True, before=14, after=8)',
     '    h1(doc, "5 ЭКСПЕРИМЕНТАЛЬНАЯ ПРОВЕРКА РАБОТОСПОСОБНОСТИ")'),
    ('    add_text(doc, "5.1 Условия контрольного примера", left=True, bold=True, before=6, after=4)',
     '    h2(doc, "5.1 Условия контрольного примера")'),
    ('    add_text(doc, "5.2 Проверяемые сценарии и результаты", left=True, bold=True, before=8, after=4)',
     '    h2(doc, "5.2 Проверяемые сценарии и результаты")'),
    ('    add_text(doc, "5.3 Ожидаемый отказ загрузки", left=True, bold=True, before=8, after=4)',
     '    h2(doc, "5.3 Ожидаемый отказ загрузки")'),
    ('    add_text(doc, "ЗАКЛЮЧЕНИЕ", center=True, bold=True, before=14, after=8)',
     '    h1(doc, "ЗАКЛЮЧЕНИЕ")'),
    ('    add_text(doc, "СПИСОК ИСПОЛЬЗУЕМОЙ ЛИТЕРАТУРЫ", center=True, bold=True, before=14, after=8)',
     '    h1(doc, "СПИСОК ИСПОЛЬЗУЕМОЙ ЛИТЕРАТУРЫ")'),
    ('    page_break(doc)\n    add_text(doc, "ПРИЛОЖЕНИЕ А", center=True, bold=True, after=6)',
     '    h1(doc, "ПРИЛОЖЕНИЕ А")'),
]
for a, b in pairs:
    if a not in t:
        print("MISSING", a[:90])
    else:
        t = t.replace(a, b, 1)
        print("ok")
p.write_text(t, encoding="utf-8")
