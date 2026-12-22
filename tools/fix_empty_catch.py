#!/usr/bin/env python3
"""
Transform empty catch blocks to log the exception.

Zero behavioral impact: the exception is still caught and swallowed;
we only add a Logger.LogError call inside the body. Control flow,
return values, and exception handling semantics are unchanged.

Handles:
  1. catch { }            -> catch (Exception ex) { Logger...; }
  2. catch (Type ex) { } -> catch (Type ex) { Logger...; }
  3. catch (Type) { }     -> catch (Type ex) { Logger...; }

Only transforms bodies that are truly empty or comment-only.
Preserves the original BOM state of each file.
"""
import re
import sys
import os

CATCH_RE = re.compile(
    r'catch\s*(\(\s*([A-Za-z0-9_.]+)?\s*([A-Za-z0-9_]+)?\s*\))?\s*\{([^{}]*)\}',
    re.MULTILINE
)

def is_empty_body(body):
    b = body.strip()
    if b == '':
        return True
    b2 = re.sub(r'//[^\n]*', '', b)
    b2 = re.sub(r'/\*.*?\*/', '', b2, flags=re.DOTALL)
    if b2.strip() == '':
        return True
    return False

def transform_file(path, dry_run=False):
    with open(path, 'rb') as f:
        raw = f.read()
    has_bom = raw.startswith(b'\xef\xbb\xbf')
    src = raw.decode('utf-8-sig')

    original = src
    count = [0]

    def repl(m):
        body = m.group(4)
        if not is_empty_body(body):
            return m.group(0)
        type_group = m.group(2)
        name_group = m.group(3)
        ex_var = name_group if name_group else 'ex'
        log_stmt = 'Logger.LogError("catch", ex.Message, ex.StackTrace)'
        if type_group:
            header = f'catch ({type_group} {ex_var})'
        else:
            header = 'catch (Exception ex)'
        count[0] += 1
        return f'{header} {{ {log_stmt}; }}'

    src = CATCH_RE.sub(repl, src)

    if src != original:
        if not dry_run:
            data = src.encode('utf-8')
            if has_bom:
                data = b'\xef\xbb\xbf' + data
            with open(path, 'wb') as f:
                f.write(data)
        return count[0]
    return 0

def main():
    dry_run = '--dry-run' in sys.argv
    paths = [a for a in sys.argv[1:] if not a.startswith('--')]
    total = 0
    for p in paths:
        if os.path.isfile(p) and p.endswith('.cs'):
            n = transform_file(p, dry_run)
            if n:
                print(f'{n}\t{p}')
            total += n
    print(f'TOTAL: {total}', file=sys.stderr)

if __name__ == '__main__':
    main()