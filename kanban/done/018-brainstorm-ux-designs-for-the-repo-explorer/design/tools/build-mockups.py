"""Build design/mockups/<option>.html from design/tools/mockup-source and design/data.

Usage: python3 -I build-mockups.py
Stdlib only. Each mockup is one self-contained file: shell.html, then shared.html's CSS and JS, the real maps
(compacted), and the option partial's CSS, markup and JS, all inlined. A partial holds its parts
under <!-- section: css|body|js --> markers. No network, no framework.
"""
import json
import re
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
DESIGN = os.path.dirname(HERE)
SOURCE = os.path.join(HERE, "mockup-source")
OPTIONS = ["outline", "jump", "endpoint-atlas", "slice-board"]
REPOSITORIES = ["timewarp-dev-tools", "timewarp-architecture"]


def compact(m):
    kinds, namespaces, folders = [], [], []

    def index(table, value):
        if value not in table:
            table.append(value)
        return table.index(value)

    projects = []
    for p in m["projects"]:
        slices = []
        for s in p["slices"]:
            types = []
            for t in s["types"]:
                full, name = t["fullName"], t["name"]
                assert full == name or full.endswith("." + name), full
                ns = full[: len(full) - len(name) - 1] if full != name else ""
                folder, _, file = t["location"].rpartition("/")
                types.append([index(kinds, t["kind"]), name, index(namespaces, ns), index(folders, folder), file, t["anchor"]])
            slices.append([s["label"], s["tier"], types])
        projects.append({"n": p["name"], "p": p["relativePath"], "r": p["sliceRoot"], "c": p["typeCount"], "s": slices})
    routes = [[r["verb"], r["template"], r["request"], r["requestFullName"], r["handler"], r.get("handlerLocation")] for r in m["routes"]]
    return {
        "source": m["source"], "root": m["root"], "loadTime": m["loadTime"],
        "projectCount": m["projectCount"], "typeCount": m["typeCount"], "routeCount": m["routeCount"],
        "diagnostics": m["diagnostics"], "kinds": kinds, "namespaces": namespaces, "folders": folders,
        "projects": projects, "routes": routes,
    }


def read(name):
    with open(os.path.join(SOURCE, name), encoding="utf-8") as f:
        return f.read()


def sections(name):
    """Split a partial into its css, body and js sections (the <style> and <script> tags dropped)."""
    text = read(name)
    parts = {}
    for match in re.finditer(r"<!-- section: (\w+) -->\n(.*?)(?=<!-- section: |\Z)", text, re.S):
        body = match.group(2)
        body = re.sub(r"^<(style|script)>\n|</(style|script)>\n?$", "", body.strip() + "\n", flags=re.M)
        parts[match.group(1)] = body.rstrip("\n")
    title = re.match(r"<!-- title: (.*?) -->", text)
    parts["title"] = title.group(1) if title else ""
    return parts


def main():
    maps = {}
    for repository in REPOSITORIES:
        with open(os.path.join(DESIGN, "data", repository + ".json"), encoding="utf-8") as f:
            maps[repository] = compact(json.load(f))
    data = json.dumps(maps, separators=(",", ":")).replace("</", "<\\/")
    shared = sections("shared.html")
    shell = read("shell.html")
    os.makedirs(os.path.join(DESIGN, "mockups"), exist_ok=True)
    for option in sys.argv[1:] or OPTIONS:
        part = sections(option + ".html")
        page = (shell.replace("{{TITLE}}", part["title"])
                .replace("{{COMMON_CSS}}", shared["css"])
                .replace("{{OPTION_CSS}}", part["css"])
                .replace("{{DATA}}", data)
                .replace("{{COMMON_JS}}", shared["js"])
                .replace("{{OPTION_JS}}", part["js"])
                .replace("{{BODY}}", part["body"]))
        out = os.path.join(DESIGN, "mockups", option + ".html")
        with open(out, "w", encoding="utf-8") as f:
            f.write(page)
        print(f"{out}: {len(page) // 1024} KiB")


main()
