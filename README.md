CSV Translator & Replacer
Batch CSV Processing Tool | Python & C# (.NET) versions

Инструмент для массовой обработки CSV-файлов. Поддерживает два режима: уперевод через Google Translate (с сохранением латинских терминов) и массовую замену текста по списку.

 (RUSSIAN)
 Основные возможности
Режим Перевода: Переводит текст, не трогая TID_ названия

Режим Замены: Быстрая замена строк (поддержка ЧТО=НА_ЧТО или пошаговый ввод).

Авто-определение: Сам понимает разделитель (запятая или точка с запятой).

Безопасность: Автосохранение при нажатии Ctrl+C в папку autosafe.

 Установка и запуск для чайников

Python (дольше перевод)
Установите зависимость:

Bash
pip install deep-translator

Положите CSV в папку input/.

Запустите скрипт:

Bash
python script.py

C# (Быстрее)
В папке проекта инициализируйте среду:


dotnet add package CsvHelper


Запустите:

Bash
dotnet run


CSV Translator & Replacer
Batch CSV Processing Tool | Python & C# (.NET) versions

A tool for batch processing CSV files. Supports two modes: translation via Google Translate (keeping Latin terms) and batch text replacement using a list.

(ENGLISH)
Main Features
Translation Mode: Translates text without touching TID_ names

Replacement Mode: Quick string replacement (supports WHAT=TO_WHAT or step-by-step input).

Auto-Detection: Automatically detects the separator (comma or semicolon).

Safety: Auto-saves to the autosafe folder when Ctrl+C is pressed.

Installation and Running for Beginners

Python (slower translation)
Install the dependency:

Bash
pip install deep-translator

Place the CSV file in the input/ folder.

Run the script:

Bash
python script.py

C# (faster)
Initialize the environment in the project folder:


dotnet add package CsvHelper

Run:

Bash
dotnet run