"""Generate 0011_reference_data.sql from docs/product/service-categories.md."""
import re
import sys
from pathlib import Path

src = Path(sys.argv[1]).read_text(encoding="utf-8")
out = Path(sys.argv[2])


def q(s: str) -> str:
    return "'" + s.replace("'", "''") + "'"



# Trades table: | # | `slug` | English | Hindi |
trades = []
for line in src.splitlines():
    m = re.match(r"^\|\s*(\d+)\s*\|\s*`([a-z0-9-]+)`\s*\|\s*(.+?)\s*\|\s*(.+?)\s*\|$", line)
    if m:
        trades.append((int(m.group(1)), m.group(2), m.group(3), m.group(4)))

# Services: "### N. Title" followed by | `slug` | English | Hindi |
services = {}
current = None
for line in src.splitlines():
    h = re.match(r"^###\s+(\d+)\.", line)
    if h:
        current = int(h.group(1))
        services[current] = []
        continue
    m = re.match(r"^\|\s*`([a-z0-9-]+)`\s*\|\s*(.+?)\s*\|\s*(.+?)\s*\|$", line)
    if m and current is not None:
        services[current].append((m.group(1), m.group(2), m.group(3)))

assert len(trades) == 16, len(trades)
total = sum(len(v) for v in services.values())

lines = [
    "-- 0011: reference data. GENERATED from docs/product/service-categories.md; edit that file and regenerate.",
    f"-- {len(trades)} trades, {total} services. English names are reviewed; Hindi names are drafts (is_reviewed = false).",
    "",
    "-- Trades (top-level categories)",
    "INSERT INTO categories (slug, sort_order) VALUES",
    ",\n".join(f"  ({q(slug)}, {n * 10})" for n, slug, _, _ in trades) + ";",
    "",
    "-- Services (child categories)",
]
for n, slug, _, _ in trades:
    svc = services[n]
    lines.append(f"INSERT INTO categories (parent_id, slug, sort_order)")
    lines.append(f"SELECT p.id, v.slug, v.sort_order FROM categories p, (VALUES")
    lines.append(",\n".join(f"  ({q(s)}, {i * 10})" for i, (s, _, _) in enumerate(svc, 1)))
    lines.append(f") AS v(slug, sort_order) WHERE p.slug = {q(slug)};")
    lines.append("")

all_names = [(slug, en, hi) for _, slug, en, hi in trades] + [
    t for n in sorted(services) for t in services[n]
]
lines.append("-- Translations")
lines.append("INSERT INTO category_translations (category_id, locale, name, is_reviewed)")
lines.append("SELECT c.id, v.locale, v.name, v.is_reviewed FROM categories c JOIN (VALUES")
vals = []
for slug, en, hi in all_names:
    vals.append(f"  ({q(slug)}, 'en', {q(en)}, true)")
    vals.append(f"  ({q(slug)}, 'hi', {q(hi)}, false)")
lines.append(",\n".join(vals))
lines.append(") AS v(slug, locale, name, is_reviewed) ON v.slug = c.slug;")
lines.append("")

evidence = [
    # code, category, required, sort, en name, hi draft
    ("aadhaar_card", "identity", True, 10, "Aadhaar card (front and back)", "आधार कार्ड (आगे और पीछे)"),
    ("voter_id", "identity", False, 20, "Voter ID card", "मतदाता पहचान पत्र"),
    ("pan_card", "identity", False, 30, "PAN card", "पैन कार्ड"),
    ("driving_licence", "identity", False, 40, "Driving licence", "ड्राइविंग लाइसेंस"),
    ("pm_vishwakarma_certificate", "community", False, 50, "PM Vishwakarma certificate or ID card", "पीएम विश्वकर्मा प्रमाणपत्र या पहचान पत्र"),
    ("samaj_letter", "community", False, 60, "Letter from a samaj or community organisation", "समाज या सामुदायिक संगठन का पत्र"),
    ("caste_certificate", "community", False, 70, "Caste certificate", "जाति प्रमाणपत्र"),
    ("skill_certificate", "skill", False, 80, "Skill or training certificate (ITI etc.)", "कौशल या प्रशिक्षण प्रमाणपत्र (आईटीआई आदि)"),
    ("work_reference", "skill", False, 90, "Work reference or experience letter", "काम का संदर्भ या अनुभव पत्र"),
]
lines.append("-- Verification evidence types (decision D9: full Aadhaar required, everything else optional)")
lines.append("INSERT INTO evidence_types (code, category, is_required, sort_order) VALUES")
lines.append(",\n".join(f"  ({q(c)}, {q(cat)}, {'true' if req else 'false'}, {s})" for c, cat, req, s, _, _ in evidence) + ";")
lines.append("")
lines.append("INSERT INTO evidence_type_translations (evidence_type_id, locale, name, is_reviewed)")
lines.append("SELECT e.id, v.locale, v.name, v.is_reviewed FROM evidence_types e JOIN (VALUES")
ev = []
for c, _, _, _, en, hi in evidence:
    ev.append(f"  ({q(c)}, 'en', {q(en)}, true)")
    ev.append(f"  ({q(c)}, 'hi', {q(hi)}, false)")
lines.append(",\n".join(ev))
lines.append(") AS v(code, locale, name, is_reviewed) ON v.code = e.code;")
lines.append("")

out.write_text("\n".join(lines), encoding="utf-8")
print(f"trades={len(trades)} services={total} evidence={len(evidence)}")
