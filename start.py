import os
import csv
import re
import sys
import time
import shutil
import signal
from pathlib import Path
from datetime import datetime, timedelta
from deep_translator import GoogleTranslator

# Конфигурация папок
INPUT_DIR = Path("input")
OUTPUT_DIR = Path("output")
AUTOSAFE_DIR = Path("autosafe")

# Регулярка для защиты латиницы
LATIN_PHRASE_RE = re.compile(r"[A-Za-z0-9]+(?:[ \t\-\./][A-Za-z0-9]+)*")

PROCESS_STATE = {
    "enabled": False,
    "rows_total": 0,
    "current_rows": [],
    "delimiter": ";",
    "input_name": ""
}

def clear_old_autosaves(days=1):
    """Удаляет старые автосейвы старше 24 часов"""
    now = time.time()
    for f in AUTOSAFE_DIR.glob("as_*"):
        if f.is_file() and now - f.stat().st_mtime > (days * 86400):
            f.unlink()

def ensure_dirs():
    INPUT_DIR.mkdir(exist_ok=True)
    OUTPUT_DIR.mkdir(exist_ok=True)
    AUTOSAFE_DIR.mkdir(exist_ok=True)
    clear_old_autosaves()

def detect_delimiter(sample: str):
    try:
        sniffer = csv.Sniffer()
        dialect = sniffer.sniff(sample, delimiters=[',', ';'])
        return dialect.delimiter
    except:
        return ";"

def translate_text(text: str, target_lang: str):
    if not text: return text
    try:
        return GoogleTranslator(source='auto', target=target_lang).translate(text)
    except:
        return text

def autosave_now(reason="manual"):
    state = PROCESS_STATE
    if not state["enabled"]: return
    ts = datetime.now().strftime("%H%M%S")
    dest = AUTOSAFE_DIR / f"as_{reason}_{ts}_{state['input_name']}"
    try:
        with dest.open("w", encoding="utf-8", newline='') as f:
            writer = csv.writer(f, delimiter=state["delimiter"])
            writer.writerows(state["current_rows"])
    except:
        pass

def signal_handler(sig, frame):
    print("\n\n[!] ПРЕРВАНО! СОХРАНЯЮ ПРОГРЕСС В AUTOSAFE...")
    autosave_now(reason="CTRL_C")
    sys.exit(0)

def main():
    ensure_dirs()
    os.system('cls' if os.name == 'nt' else 'clear')
    
    print("="*50)
    print("       CSV TRANSLATOR & REPLACER (CAPS EDITION)")
    print("           BY WANYAKEK")
    print("="*50)

    filename = input(" > ИМЯ ФАЙЛА (НАПРИМЕР ru.csv): ").strip()
    input_path = INPUT_DIR / filename
    if not input_path.exists():
        print(f" [!] ОШИБКА: ФАЙЛ {input_path} НЕ НАЙДЕН.")
        return

    print("\n [1] РЕЖИМ ПЕРЕВОДА\n [2] РЕЖИМ ЗАМЕНЫ")
    mode_choice = input(" > ВЫБОР [1]: ").strip()
    mode = "replace" if mode_choice == "2" else "translate"
    
    delim_in = input(" > РАЗДЕЛИТЕЛЬ (, ИЛИ ;) [AUTO]: ").strip()
    
    replacements = []
    target_lang = ""
    if mode == "translate":
        target_lang = input(" > ЯЗЫК (uk, en, ru): ").strip()
    else:
        print(" > ВВОДИТЕ ЗАМЕНЫ (ФОРМАТ: ЧТО=НА ЧТО). ПУСТАЯ СТРОКА - ЗАПУСК.")
        while True:
            line = input("   + ").strip()
            if not line: break
            if "=" in line:
                replacements.append(line.split("=", 1))
            else:
                rep_to = input(f"     ЗАМЕНИТЬ '{line}' НА: ").strip()
                replacements.append([line, rep_to])

    # Чтение файла
    with input_path.open("r", encoding="utf-8-sig", newline='') as f:
        content = f.read()
        delimiter = delim_in if delim_in in [',', ';'] else detect_delimiter(content[:4096])
        f.seek(0)
        rows = list(csv.reader(f, delimiter=delimiter))

    total = len(rows)
    PROCESS_STATE.update({"enabled": True, "rows_total": total, "delimiter": delimiter, "input_name": filename})
    signal.signal(signal.SIGINT, signal_handler)
    
    start_time = time.time()
    final_rows = []

    print(f"\n[СТАРТ] ОБРАБОТКА {total} СТРОК...")
    print("-" * 50)

    for idx, row in enumerate(rows):
        res_row = list(row)
        if len(res_row) >= 2:
            val = res_row[1]
            if mode == "translate":
                # Защита латиницы
                parts = LATIN_PHRASE_RE.findall(val)
                temp = val
                for i, p in enumerate(parts): temp = temp.replace(p, f"{{{i}}}")
                trans = translate_text(temp, target_lang)
                if trans:
                    for i, p in enumerate(parts): trans = trans.replace(f"{{{i}}}", p)
                    res_row[1] = trans.upper() # ДЕЛАЕМ КАПСОМ
            else:
                new_val = val
                for src, dst in replacements:
                    new_val = new_val.replace(src, dst)
                res_row[1] = new_val.upper() # ДЕЛАЕМ КАПСОМ
        
        final_rows.append(res_row)
        PROCESS_STATE["current_rows"] = final_rows
        
        # Обновление UI и ETA
        if (idx + 1) % 5 == 0 or idx + 1 == total:
            elapsed = time.time() - start_time
            speed = (idx + 1) / elapsed
            eta = str(timedelta(seconds=int((total - (idx + 1)) / speed)))
            sys.stdout.write(f"\r ПРОГРЕСС: {idx+1}/{total} | СКОРОСТЬ: {speed:.1f} СТР/С | ОСТАЛОСЬ: {eta}   ")
            sys.stdout.flush()

        if (idx + 1) % 50 == 0:
            autosave_now(reason="ИНТЕРВАЛ")

    # Итоговое сохранение
    out_name = f"{filename}" # Сохраняем просто как {name}.csv
    with (OUTPUT_DIR / out_name).open("w", encoding="utf-8", newline='') as f:
        csv.writer(f, delimiter=delimiter).writerows(final_rows)

    print(f"\n\n[ГОТОВО] ФАЙЛ СОХРАНЕН: output/{out_name}")
    print("="*50)

if __name__ == "__main__":
    main()