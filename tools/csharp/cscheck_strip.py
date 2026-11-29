def strip(code):
    """Remove comments, strings, char literals. Keeps line structure."""
    out = []
    i = 0
    n = len(code)
    while i < n:
        c = code[i]
        nxt = code[i + 1] if i + 1 < n else ''
        if c == '/' and nxt == '/':
            while i < n and code[i] != '\n':
                i += 1
            continue
        if c == '/' and nxt == '*':
            i += 2
            while i < n and not (code[i] == '*' and i + 1 < n and code[i + 1] == '/'):
                if code[i] == '\n':
                    out.append('\n')
                i += 1
            i += 2
            continue
        if c == '$' and nxt == '"':
            # interpolated string: keep the expressions inside {} (they are code), drop literal text
            i += 2
            depth = 0
            buf = []
            while i < n:
                ch = code[i]
                if depth == 0:
                    if ch == '\\':
                        i += 2
                        continue
                    if ch == '"':
                        i += 1
                        break
                    if ch == '{':
                        if i + 1 < n and code[i + 1] == '{':
                            i += 2
                            continue
                        depth = 1
                        buf.append(' (')
                        i += 1
                        continue
                    i += 1
                    continue
                else:
                    if ch == '{':
                        depth += 1
                    elif ch == '}':
                        depth -= 1
                        if depth == 0:
                            buf.append(') ')
                            i += 1
                            continue
                    elif ch == '"':
                        # nested plain string inside interpolation hole
                        i += 1
                        while i < n and code[i] != '"':
                            if code[i] == '\\':
                                i += 1
                            i += 1
                        i += 1
                        buf.append('""')
                        continue
                    elif ch == ':' and depth == 1:
                        # format specifier: skip to closing brace
                        while i < n and code[i] != '}':
                            i += 1
                        continue
                    buf.append(ch)
                    i += 1
            out.append('""' + ''.join(buf))
            continue
        if c == '@' and nxt == '"':
            i += 2
            while i < n:
                if code[i] == '"' and i + 1 < n and code[i + 1] == '"':
                    i += 2
                    continue
                if code[i] == '"':
                    i += 1
                    break
                i += 1
            out.append('""')
            continue
        if c == '"':
            i += 1
            while i < n and code[i] != '"':
                if code[i] == '\\':
                    i += 1
                i += 1
            i += 1
            out.append('""')
            continue
        if c == "'":
            j = i + 1
            if j < n and code[j] == '\\':
                j += 2
            else:
                j += 1
            if j < n and code[j] == "'":
                out.append("' '")
                i = j + 1
                continue
        out.append(c)
        i += 1
    return ''.join(out)


