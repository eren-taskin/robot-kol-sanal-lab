"""RAL-TST 2.1, Tablo 7 (RAL-REQ gereksinimleri) ve Tablo 8 (web kılavuzu gereksinimleri): gereksinim -> testler.

RAL-REQ 1.2'nin yeni iki gereksinimi (RAL.I.18, RAL.I.19) RAL-TST 2.1'de yoktur; bu raporda RAL.WT.7'ye eklenen
adımlarla doğrulanır (RAL-TRP 1.0, Bölüm 5).
"""

TABLE7 = """
F.1 IT.1 IT.2 IT.3 AT.1|F.2 IT.6 AT.2|F.3 IT.6 AT.1|F.4 IT.4 AT.1|F.5 AT.1 AT.21|F.6 IT.4 AT.1|F.7 IT.2 IT.4 AT.5 AT.14|
F.8 IT.11 AT.5|F.9 IT.12|F.10 IT.17 AT.10|F.11 IT.1 IT.21 AT.27|F.12 IT.18 AT.15 AT.27|F.13 IT.19 AT.17|
F.14 IT.17 IT.18 AT.20|F.15 IT.3 IT.7|F.16 IT.7|F.17 IT.8|F.18 IT.5|F.19 AT.25|F.20 AT.11|F.21 IT.13 AT.24|F.22 IT.14|
F.23 IT.9 AT.21|F.24 IT.9 AT.2|F.25 AT.1|F.26 AT.8 AT.26 AT.28|F.27 IT.10 AT.3 AT.28|F.28 IT.11 AT.8 AT.28|F.29 IT.11 AT.9|
F.30 IT.9 IT.10 AT.3|F.31 IT.23 AT.26|F.32 IT.15 AT.4|F.33 IT.1 IT.15 AT.4 AT.28|F.34 IT.16 AT.21|F.35 IT.20 AT.14|
F.36 IT.20 AT.13|F.37 IT.16 AT.15|F.38 IT.16 AT.16|F.39 IT.19 AT.17|F.40 IT.18 AT.18|F.41 IT.16 IT.20 AT.19|F.42 IT.20 AT.20|
F.43 IT.21 AT.1 AT.17 AT.25|F.44 AT.1|F.45 IT.24 AT.27|F.46 IT.22 AT.22|F.47 IT.22 AT.22|F.48 IT.22 AT.23|F.49 IT.28 AT.28 AT.29|
P.1 AT.3 AT.8|P.2 AT.4 AT.8|P.3 IT.28 AT.5 AT.29|P.8 AT.11|P.11 IT.26|P.16 AT.10|P.20 AT.20|
I.1 AT.27|I.2 AT.27|I.3 AT.27|I.4 AT.27|I.5 AT.27|I.6 AT.21|I.7 IT.16 AT.21|I.8 AT.27|I.9 IT.22 AT.22 AT.23|I.10 AT.27|
I.11 IT.22 AT.22 AT.28|I.12 IT.22 AT.23|I.13 AT.27|I.14 AT.27|I.15 AT.28|I.16 AT.27|I.17 AT.21|
Q.1 IT.27 AT.28|Q.2 AT.27|Q.3 AT.28|Q.4 IT.27|Q.5 AT.28|Q.6 AT.28|C.1 AT.28|C.2 AT.28|C.3 AT.28|C.4 AT.28|C.5 AT.28|C.6 AT.28
"""

TABLE8 = """
S.1 WT.9|S.2 WT.1 WT.9|S.3 WT.9|S.4 WT.9|S.5 WT.7|S.6 WT.3 WT.4 WT.5|S.7 WT.3 WT.9|S.8 WT.2 WT.6 WT.8|S.9 WT.7|
D.1 WT.9|D.2 WT.9|D.3 WT.5 WT.6 WT.7 WT.8|D.4 WT.1 WT.4
"""

# RAL-REQ 1.2'de eklenen, RAL-TST 2.1'de olmayan gereksinimler: bu raporda WT.7'nin eklenen adımları.
ADDED = {"I.18": ["WT.7"], "I.19": ["WT.7"]}

# Hangi gereksinim hangi testin hangi adımlarına dayanır (yalnız bir testin bir kısmına dayananlar; yoksa testin tamamı).
# Bir testin kalan adımı yalnız bu adımlara bağlı gereksinimleri düşürür.
STEP_SCOPE = {
    ("I.18", "WT.7"): [6], ("I.19", "WT.7"): [7],
    ("S.5", "WT.7"): [1, 2, 3, 4], ("S.9", "WT.7"): [5], ("D.3", "WT.7"): [1, 2, 3, 4, 5],
}


def parse(text, prefix):
    out = {}
    for item in text.replace("\n", "").split("|"):
        parts = item.split()
        if parts:
            out[prefix + parts[0]] = ["RAL." + t for t in parts[1:]]
    return out


def requirements():
    """[(requirement, [tests], source)] in the order of the tables."""
    rows = [(r, t, "RAL-TST Table 7") for r, t in parse(TABLE7, "RAL.").items()]
    rows += [(r, t, "RAL-TST Table 8") for r, t in parse(TABLE8, "WEB.").items()]
    rows += [("RAL." + r, ["RAL." + x for x in t], "RAL-REQ 1.2, added to WT.7 here") for r, t in ADDED.items()]
    return rows
