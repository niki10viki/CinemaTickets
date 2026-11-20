#!/usr/bin/env bash
# Перевірки стандарту кодування, яких немає в аналізаторах Roslyn (CODING_STANDARD.md, розділ 6):
#   F-07 рядок коду не довший за 100 символів;
#   S-14 файл коду не довший за 500 рядків;
#   A-07 придушення діагностики директивою #pragma warning disable заборонено.
# Запуск з кореня репозиторію: bash build/check-limits.sh (перед комітом і в конвеєрі CI).
set -u
export LC_ALL=C.UTF-8

max_line_length=100
max_file_lines=500
status=0
checked=0

while IFS= read -r file; do
    checked=$((checked + 1))
    line_number=0
    while IFS= read -r line || [ -n "$line" ]; do
        line_number=$((line_number + 1))
        line=${line%$'\r'}
        if [ ${#line} -gt "$max_line_length" ]; then
            echo "$file:$line_number: F-07 рядок має ${#line} символів, межа $max_line_length"
            status=1
        fi
    done < "$file"
    if [ "$line_number" -gt "$max_file_lines" ]; then
        echo "$file: S-14 файл має $line_number рядків, межа $max_file_lines"
        status=1
    fi
done < <(git ls-files '*.cs')

if git grep -n "#pragma warning disable" -- '*.cs'; then
    echo "A-07 придушення директивою #pragma заборонено: використовуйте .editorconfig або SuppressMessage"
    status=1
fi

if [ "$status" -eq 0 ]; then
    echo "Межі стандарту дотримано: перевірено $checked файлів"
fi
exit "$status"
