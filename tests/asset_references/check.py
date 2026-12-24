"""Check the image references loaded at startup without a Caesar III installation."""

import re
from pathlib import Path
from xml.etree import ElementTree

root = Path(__file__).resolve().parents[2]
graphics = root / "res/assets/Graphics"
# Compare names as strings so a Windows checkout catches Linux filename issues.
pngs = {p.relative_to(graphics).as_posix() for p in graphics.glob("*/*.png")}
groups = {}
errors = []

for xml in sorted(graphics.glob("*.xml")):
    assets = ElementTree.parse(xml).getroot()
    group = assets.attrib["name"]
    seen = groups[group] = set()
    for image in assets.findall("image"):
        name = image.get("id")
        for part in image.iter():
            if part.get("group") == "this":
                reference = part.get("image")
                if reference not in seen:
                    errors.append(f"{xml.name} / {name}: unknown image {reference}")
            elif part.get("src"):
                path = f"{group}/{part.get('src')}.png"
                if path not in pngs:
                    errors.append(f"{xml.name} / {name}: missing {path}")
        if name:
            if name in seen:
                errors.append(f"{xml.name}: duplicate image {name}")
            seen.add(name)

# These literal names are resolved by assets_init and building_properties_init.
for source, pattern in (
    ("assets/assets.c", r'assets_get_image_id\(\s*"([^"]+)",\s*"([^"]+)"\s*\)'),
    ("building/properties.c", r'\.custom_asset\.group\s*=\s*"([^"]+)",\s*\.custom_asset\.id\s*=\s*"([^"]+)"'),
):
    text = (root / "src" / source).read_text(encoding="utf-8")
    matches = re.findall(pattern, text)
    if not matches:
        errors.append(f"{source}: no image lookups found")
    for group, name in matches:
        if name not in groups.get(group, ()):
            errors.append(f"{source}: unknown image {group}/{name}")

if errors:
    raise SystemExit("\n".join(errors))
print(f"Checked XML references and startup lookups in {len(groups)} image groups.")
