"""
OMX-TRP incelemeleri (OMX.IN.2, IN.3, IN.5): kaynak dosyaları okur, kurallara göre sayar, sonucu JSON olarak yazar.

  IN.3  dosya <= 250 satır; elle yazılmış metot <= 40 satır (gövde, açılan ve kapanan süslü parantez dahil; *.Designer.cs
        üretilmiş sayılır); her tür ve her public üye /// <summary> ile, özet Türkçe (Türkçe harf ya da sık Türkçe sözcük).
  IN.2  çekirdekte Windows Forms, zamanlayıcı, saat kullanımı.
  IN.5  çekirdekte görüntü birimine (derece, milimetre, milisaniye) çevirme.

Çalıştırma (depo kökünden):  python -I docs/test_raporu/araclar/inceleme.py docs/test_raporu/araclar/inceleme.json
"""
import json
import os
import re
import sys

GROUPS = {
    "web: RobotArm.Simulation": ("src/RobotArm.Simulation", (".cs",)),
    "web: RobotArm.Api": ("src/RobotArm.Api", (".cs",)),
    "web: RobotArm.Web (TypeScript)": ("src/RobotArm.Web/src", (".ts", ".tsx")),
    "WinForms: RobotArmLab.Core": ("legacy/updated-interface/RobotArmLab.Core", (".cs",)),
    "WinForms: RobotArmLab.Forms": ("legacy/updated-interface/RobotArmLab.Forms", (".cs",)),
}
SKIP_DIRS = {"bin", "obj", "node_modules", "dist"}
TURKISH = re.compile(r"[çğıöşüÇĞİÖŞÜ]")
ENGLISH = re.compile(r"\b(the|of|and|is|are|returns?|for|with|this|that|from|when|which|to|an?)\b", re.IGNORECASE)
TYPE_DECL = re.compile(r"^\s*(?:\[[^\]]*\]\s*)*(?:(?:public|internal|private|protected|static|sealed|abstract|partial|readonly|record|ref|unsafe|file)\s+)*"
                       r"(class|struct|interface|enum|record)\s+([A-Za-z_][A-Za-z0-9_]*)")
PUBLIC_MEMBER = re.compile(r"^\s*public\s+(?!class\b|struct\b|interface\b|enum\b|record\b|sealed\s+class|static\s+class|partial\s+class|abstract\s+class)")
METHOD_SIG = re.compile(r"^\s*(?:(?:public|private|protected|internal|static|virtual|override|abstract|sealed|async|extern|new|unsafe|partial|readonly)\s+)*"
                        r"[A-Za-z_][\w<>\[\],.? ()]*?\s+[A-Za-z_]\w*\s*(?:<[^>]*>)?\s*\([^;]*$")
CONTROL = re.compile(r"^\s*(if|for|foreach|while|switch|catch|using|lock|return|else|do|try|fixed|checked|unchecked|new|await|throw|yield|case)\b"
                     r"|\b(class|record|struct|interface)\b")


def files(root, exts):
    for d, dirs, names in os.walk(root):
        dirs[:] = [x for x in dirs if x not in SKIP_DIRS]
        for n in sorted(names):
            if n.endswith(exts):
                yield os.path.join(d, n).replace("\\", "/")


def strip_code(text):
    """Yorumları, karakter ve dize sabitlerini boşlukla değiştirir (satır sayısı korunur)."""
    out, i, n = [], 0, len(text)
    while i < n:
        c = text[i]
        if text.startswith("//", i):
            j = text.find("\n", i)
            j = n if j < 0 else j
            out.append(" " * (j - i)); i = j
        elif text.startswith("/*", i):
            j = text.find("*/", i + 2)
            j = n if j < 0 else j + 2
            out.append(re.sub(r"[^\n]", " ", text[i:j])); i = j
        elif c in "\"'" or (c in "@$" and i + 1 < n and text[i + 1] in "\"@$"):
            j = i
            verbatim = False
            while j < n and text[j] in "@$":
                verbatim |= text[j] == "@"; j += 1
            if j >= n or text[j] not in "\"'":
                out.append(c); i += 1; continue
            q = text[j]; j += 1
            while j < n:
                if not verbatim and text[j] == "\\":
                    j += 2; continue
                if text[j] == q:
                    if verbatim and j + 1 < n and text[j + 1] == q:
                        j += 2; continue
                    j += 1; break
                j += 1
            out.append(re.sub(r"[^\n]", " ", text[i:j])); i = j
        else:
            out.append(c); i += 1
    return "".join(out)


def long_methods(path, raw):
    code = strip_code(raw).split("\n")
    found, k = [], 0
    while k < len(code):
        line = code[k]
        if METHOD_SIG.match(line) and not CONTROL.search(line) and "=>" not in line and "=" not in line.split("(")[0]:
            # imza birkaç satır sürebilir: açılan süslü paranteze dek ilerle
            j = k
            while j < len(code) and "{" not in code[j] and ";" not in code[j] and "=>" not in code[j]:
                j += 1
            if j < len(code) and "{" in code[j] and ";" not in code[j].split("{")[0]:
                depth, end = 0, j
                for end in range(j, len(code)):
                    depth += code[end].count("{") - code[end].count("}")
                    if depth <= 0:
                        break
                length = end - j + 1
                name = re.search(r"([A-Za-z_]\w*)\s*(?:<[^>]*>)?\s*\(", line)
                if length > 40:
                    found.append(dict(file=path, line=k + 1, name=name.group(1) if name else "?", lines=length))
                k = end + 1
                continue
        k += 1
    return found


def summary_before(lines, k):
    j = k - 1
    while j >= 0 and (lines[j].strip().startswith("[") or lines[j].strip() == ""
                      or (lines[j].strip().startswith("//") and not lines[j].strip().startswith("///"))
                      or re.search(r"(\)\]|,)$", lines[j].strip())):  # birkaç satıra yayılan öznitelik
        if lines[j].strip() == "":
            return None
        j -= 1
    text = []
    while j >= 0 and lines[j].strip().startswith("///"):
        text.insert(0, lines[j].strip()[3:]); j -= 1
    joined = " ".join(text)
    return joined if "<summary>" in joined or "<inheritdoc" in joined else None


def doc_check(path, raw, documented_partials):
    lines = raw.split("\n")
    missing, english = [], []
    for k, line in enumerate(lines):
        is_type = TYPE_DECL.match(line) is not None and not line.strip().startswith("//")
        is_member = PUBLIC_MEMBER.match(line) is not None
        if not (is_type or is_member):
            continue
        s = summary_before(lines, k)
        where = f"{path}:{k + 1}: {line.strip()[:90]}"
        t = TYPE_DECL.match(line)
        if s is None and t and "partial" in line and t.group(2) in documented_partials:
            continue  # kısmi türün özeti öbür parçasında
        if s is None:
            missing.append(where)
        elif "<inheritdoc" not in s:
            text = re.sub(r"<[^>]+>", " ", s)
            if not TURKISH.search(text) and len(ENGLISH.findall(text)) >= 2:
                english.append(where + "  //  " + text.strip()[:80])
    return missing, english


def grep(root, patterns):
    hits = []
    for p in files(root, (".cs",)):
        for k, line in enumerate(open(p, encoding="utf-8-sig").read().split("\n")):
            code = line.split("//")[0]
            for name, rx in patterns.items():
                if re.search(rx, code):
                    hits.append(dict(rule=name, file=p, line=k + 1, text=line.strip()[:120]))
    return hits


def main(out):
    result = {}
    for group, (root, exts) in GROUPS.items():
        g = dict(files=0, lines=0, long_files=[], long_methods=[], missing_summary=[], non_turkish_summary=[])
        partials = set()
        for p in files(root, (".cs",)):
            ls = open(p, encoding="utf-8-sig").read().split("\n")
            for k, line in enumerate(ls):
                t = TYPE_DECL.match(line)
                if t and "partial" in line and summary_before(ls, k):
                    partials.add(t.group(2))
        for p in files(root, exts):
            raw = open(p, encoding="utf-8-sig").read()
            n = raw.count("\n") + (0 if raw.endswith("\n") else 1)
            g["files"] += 1
            g["lines"] += n
            if n > 250:
                g["long_files"].append(dict(file=p, lines=n))
            if p.endswith(".cs") and not p.endswith(".Designer.cs"):
                g["long_methods"] += long_methods(p, raw)
                m, e = doc_check(p, raw, partials)
                g["missing_summary"] += m
                g["non_turkish_summary"] += e
        result[group] = g
    core = "src/RobotArm.Simulation"
    result["IN.2 core"] = grep(core, {
        "Windows Forms": r"System\.Windows|Forms\.", "timer": r"\bTimer\b|System\.Timers|DispatcherTimer",
        "clock": r"DateTime\.|Stopwatch|Environment\.TickCount|Thread\.Sleep|Task\.Delay"})
    result["IN.2 legacy core"] = grep("legacy/updated-interface/RobotArmLab.Core", {
        "Windows Forms": r"System\.Windows|Forms\.", "timer": r"\bTimer\b|System\.Timers|DispatcherTimer",
        "clock": r"DateTime\.|Stopwatch|Environment\.TickCount|Thread\.Sleep|Task\.Delay"})
    result["IN.5 core"] = grep(core, {
        "to degrees": r"180(\.0)?\s*/\s*Math\.PI|\bDeg\(|°",
        "to millimetres": r"\*\s*1000(\.0)?\b|Mm\b|\bmm\b",
        "to milliseconds": r"\bms\b"})
    with open(out, "w", encoding="utf-8") as fh:
        json.dump(result, fh, ensure_ascii=False, indent=1)
    for group, g in result.items():
        if isinstance(g, dict):
            print(f"{group}: {g['files']} files, {g['lines']} lines, >250: {len(g['long_files'])}, methods >40: {len(g['long_methods'])}, "
                  f"no summary: {len(g['missing_summary'])}, summary not Turkish: {len(g['non_turkish_summary'])}")
        else:
            print(f"{group}: {len(g)} hits")


if __name__ == "__main__":
    main(sys.argv[1])
