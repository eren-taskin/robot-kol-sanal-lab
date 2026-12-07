"""
OMX-TRP üreticisi: rapor_veri.py'deki satırlardan docs/test_raporu/omx-test-report.tex ve sonuclar.csv'yi yazar.
Önce trx dosyalarındaki sonuçlarla karşılaştırır: otomatik bir testin trx sonucu ile tablodaki sonuç uyuşmazsa durur.

Çalıştırma (depo kökünden):
  python -I docs/test_raporu/araclar/rapor_uret.py <trx klasörü>
"""
import csv
import glob
import os
import re
import sys
import xml.etree.ElementTree as ET

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import rapor_veri as d  # noqa: E402
import rapor_metin as t  # noqa: E402

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
RESULT_TEX = {"PASS": "Pass", "FAIL": r"\textbf{Fail}", "DEMO": "By demon\-stration", "SHOWN": "To be shown"}
RESULT_CSV = {"PASS": "pass", "FAIL": "fail", "DEMO": "by demonstration", "SHOWN": "to be shown in the presentation"}


def trx_outcomes(folder):
    ns = "{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}"
    out = {}
    for f in glob.glob(os.path.join(folder, "*.trx")):
        for u in ET.parse(f).getroot().iter(ns + "UnitTestResult"):
            name = u.get("testName")
            m = re.match(r"(OMX\.(IT|AT)\.\d+|WEB\.1)\b", name)
            if m:
                key = m.group(1)
                ok = u.get("outcome") == "Passed"
                out[key] = out.get(key, True) and ok
    return out


def check(outcomes):
    rows = [(r[0], r[3]) for r in d.IT + d.AT] + [("WEB.1", d.WEB[0][3])]
    bad = []
    for code, result in rows:
        if code not in outcomes:
            bad.append(f"{code}: trx'te yok")
        elif outcomes[code] != (result in ("PASS", "DEMO")):
            bad.append(f"{code}: tablo {result}, trx {'Passed' if outcomes[code] else 'Failed'}")
    if bad:
        sys.exit("trx ile uyuşmuyor:\n  " + "\n  ".join(bad))


def plain(tex):
    """LaTeX hücresini düz metne çevirir (CSV için)."""
    s = tex
    s = re.sub(r"\$([^$]*)\$", lambda m: math_plain(m.group(1)), s)
    for a, b in [(r"\%", "%"), (r"\_", "_"), (r"\&", "&"), (r"\#", "#"), (r"\,", " "), (r"\ ", " "), ("~", " "),
                 ("``", '"'), ("''", '"'), ("---", "-"), ("--", "-"), (r"\dots", "..."), (r"\-", "")]:
        s = s.replace(a, b)
    s = re.sub(r"\\(textbf|emph|texttt)\{([^{}]*)\}", r"\2", s)
    s = re.sub(r"\\(textbf|emph|texttt)\{([^{}]*)\}", r"\2", s)
    return re.sub(r"\s+", " ", s).strip()


def math_plain(m):
    for a, b in [(r"\times10^{", "e"), (r"\times 10^{", "e"), ("10^{", "1e"), (r"\le", "<="), (r"\ge", ">="), (r"\pm", "+/-"),
                 (r"\to", "->"), (r"\tau", "tau"), (r"\ddot q", "qdd"), (r"\dot q", "qd"), (r"\mu", "u"), ("^\\circ", " deg"),
                 (r"\times", "x"), (r"\max", "max"), (r"\dots", "..."), (r"\cdot", "·"), (r"\,", " ")]:
        m = m.replace(a, b)
    m = re.sub(r"_\{([^{}]*)\}", r"_\1", m)
    return m.replace("{", "").replace("}", "")


def rows(section):
    for r in getattr(d, section):
        date, build = (r[5], r[6]) if len(r) > 5 else ((d.DATE, d.BUILD) if section in ("IT", "AT", "IN") else ("--", "--"))
        if section == "DM":
            date, build = "--", "--"
        yield dict(code=r[0], title=r[1], measured=r[2], result=r[3], defect=r[4], date=date, build=build)


def table(section, caption, label):
    lines = [r"\begin{longtable}{@{}L{2.3cm}L{1.35cm}L{1.35cm}L{8.6cm}L{1.6cm}@{}}",
             rf"\caption{{{caption}}}\label{{{label}}}\\",
             r"\rowcolor{hdr}\textbf{Num.} & \textbf{Date} & \textbf{Build} & \textbf{Measured values} & \textbf{Result} \\",
             r"\endhead"]
    for r in rows(section):
        res = RESULT_TEX[r["result"]] + (f" ({r['defect']})" if r["defect"] else "")
        lines.append(rf"{r['code']}\newline{{\footnotesize {r['title']}}} & {r['date']} & \texttt{{{r['build']}}} & "
                     rf"{r['measured']} & {res} \\ \midrule[0.2pt]")
    lines.append(r"\end{longtable}")
    return "\n".join(lines)


def counts():
    c = {}
    for sec in ("IT", "AT", "DM", "IN", "WEB"):
        rs = list(rows(sec))
        c[sec] = (len(rs), sum(r["result"] == "PASS" for r in rs), sum(r["result"] == "FAIL" for r in rs),
                  sum(r["result"] in ("DEMO", "SHOWN") for r in rs))
    total = tuple(sum(v[i] for v in c.values()) for i in range(4))
    return c, total


def write_csv():
    path = os.path.join(OUT, "omx_sonuclar.csv")  # sonuclar.csv artık RAL-TRP 1.0 tablosu (ral_uret.py)
    with open(path, "w", newline="", encoding="utf-8") as fh:
        w = csv.writer(fh)
        w.writerow(["section", "num", "title", "date", "build", "measured_values", "result", "defect"])
        for sec in ("IT", "AT", "DM", "IN", "WEB"):
            for r in rows(sec):
                w.writerow([sec, r["code"], plain(r["title"]), r["date"], r["build"], plain(r["measured"]),
                            RESULT_CSV[r["result"]], r["defect"]])
    return path


def write_tex():
    c, total = counts()
    summary = "\n".join(
        rf"{name} & {c[k][0]} & {c[k][1]} & {c[k][2]} & {c[k][3]} \\" for k, name in
        [("IT", "Integration tests (OMX.IT)"), ("AT", "Acceptance tests (OMX.AT)"), ("DM", "Demonstrations (OMX.DM)"),
         ("IN", "Inspections (OMX.IN)"), ("WEB", "Web version (WEB)")])
    failed = ", ".join(r[0] for sec in (d.IT, d.AT, d.IN) for r in sec if r[3] == "FAIL")
    demo = ", ".join(r[0] for r in d.AT if r[3] == "DEMO")
    fill = dict(
        SUMMARY=summary, TOTAL=total[0], PASS=total[1], FAIL=total[2], DEMO=total[3], FAILED=failed, DEMOLIST=demo,
        IT=table("IT", "Integration tests", "tab:it"), AT=table("AT", "Acceptance tests", "tab:at"),
        DM=table("DM", "Demonstrations", "tab:dm"), IN=table("IN", "Inspections", "tab:in"),
        WEB=table("WEB", "Web version", "tab:web"))
    body = t.BODY
    for key, value in fill.items():
        body = body.replace("@@" + key + "@@", str(value))
    if "@@" in body:
        sys.exit("doldurulmamış yer tutucu: " + body[body.index("@@"):body.index("@@") + 30])
    path = os.path.join(OUT, "omx-test-report.tex")
    with open(path, "w", encoding="utf-8", newline="\n") as fh:
        fh.write(t.PREAMBLE + body)
    return path, total


if __name__ == "__main__":
    check(trx_outcomes(sys.argv[1]))
    print("csv:", write_csv())
    path, total = write_tex()
    print("tex:", path, "toplam/geçti/kaldı/gösterim:", total)
