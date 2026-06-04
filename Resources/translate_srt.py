#!/usr/bin/env python3
"""Translate SRT subtitles using Argos Translate (fully offline).

Requires: pip install argostranslate
The translation package downloads automatically on first use (requires internet).

Stdin:  JSON { srt: string, source: str, target: str }
Stdout: Translated SRT (same timestamps, translated text)
"""
import json
import re
import sys


def translate_srt(srt_content, from_lang, to_lang):
    from argostranslate import translate
    blocks = re.split(r'\n{2,}', srt_content.strip())
    result = []
    for block in blocks:
        block = block.strip()
        if not block:
            continue
        lines = block.split('\n')
        if len(lines) < 3:
            result.append(block)
            continue
        seq = lines[0]
        ts = lines[1]
        text = '\n'.join(lines[2:])
        if text.strip():
            try:
                translated = translate.translate(text, from_lang, to_lang)
                result.append(f"{seq}\n{ts}\n{translated}")
            except Exception:
                result.append(block)
        else:
            result.append(block)
    return '\n\n'.join(result) + '\n'


def main():
    try:
        data = json.load(sys.stdin)
    except json.JSONDecodeError as e:
        print(f"ERROR: Invalid JSON input: {e}", file=sys.stderr)
        sys.exit(1)
    srt = data.get('srt', '')
    source = data.get('source', 'en')
    target = data.get('target', 'pt')
    try:
        result = translate_srt(srt, source, target)
        sys.stdout.write(result)
    except ImportError:
        print("ERROR: argostranslate not installed. Run: pip install argostranslate", file=sys.stderr)
        sys.exit(1)
    except Exception as e:
        print(f"ERROR: {e}", file=sys.stderr)
        sys.exit(1)


if __name__ == '__main__':
    main()
