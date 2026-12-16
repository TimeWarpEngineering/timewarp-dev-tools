"""Read the Repo Explorer page HTML (as the live host rendered it) and write its map as JSON.

Usage: python3 -I extract-map.py <page.html> <out.json>
Stdlib only. Reads the data-qa hooks RepoExplorerPage.razor renders; invents nothing.
"""
import html.parser
import json
import os
import re
import sys


class PageParser(html.parser.HTMLParser):
    def __init__(self):
        super().__init__(convert_charrefs=True)
        self.stack = []  # (tag, attrs dict)
        self.map = {"root": "", "source": "", "summary": "", "loadTime": "", "diagnostics": [], "routes": [], "projects": []}
        self.capture = None  # (key, buffer)
        self.route = None
        self.td_index = -1
        self.project = None
        self.summary_spans = []
        self.slice = None
        self.type = None
        self.type_spans = []
        self.in_diag = False

    def handle_starttag(self, tag, attrs):
        a = dict(attrs)
        qa = a.get("data-qa", "")
        self.stack.append((tag, a))
        if qa == "repo-explorer-root":
            self.capture = ("root", [])
        elif qa == "repo-explorer-summary":
            self.capture = ("summary", [])
        elif qa == "repo-explorer-diagnostics":
            self.in_diag = True
        elif self.in_diag and tag == "li":
            self.capture = ("diag", [])
        elif qa == "repo-explorer-route":
            self.route = {"verb": "", "template": "", "request": "", "requestFullName": "", "handler": None, "handlerLocation": None}
            self.td_index = -1
        elif self.route is not None and tag == "td":
            self.td_index += 1
            self.capture = ("td", [])
            if self.td_index == 2:
                self.route["requestFullName"] = a.get("title", "")
        elif self.route is not None and qa == "repo-explorer-handler-link":
            self.route["handlerLocation"] = a.get("title")
            self.route["handlerAnchor"] = a.get("href", "").split("#")[-1]
        elif qa == "repo-explorer-project":
            self.project = {"name": a.get("data-project"), "relativePath": "", "typeCountText": "", "sliceRoot": "", "slices": []}
            self.summary_spans = []
        elif self.project is not None and self.slice is None and tag == "span" and self._in("summary"):
            self.capture = ("pspan", [])
        elif qa == "repo-explorer-slice":
            self.slice = {"label": a.get("data-slice"), "tier": a.get("data-tier"), "types": []}
            self.project["slices"].append(self.slice)
        elif qa == "repo-explorer-type":
            self.type = {"fullName": a.get("data-type"), "anchor": a.get("id"), "kind": "", "name": "", "location": ""}
            self.type_spans = []
        elif self.type is not None and tag == "span":
            self.capture = ("tspan", [])

    def _in(self, tag):
        return any(t == tag for t, _ in self.stack)

    def handle_data(self, data):
        if self.capture is not None:
            self.capture[1].append(data)
        if self.capture and self.capture[0] == "summary":
            pass

    def handle_endtag(self, tag):
        while self.stack and self.stack[-1][0] != tag:
            self.stack.pop()
        if self.stack:
            self.stack.pop()
        cap = self.capture
        text = lambda: " ".join("".join(cap[1]).split())
        if cap and cap[0] == "root" and tag == "span":
            self.map["root"] = text(); self.capture = None
        elif cap and cap[0] == "summary" and tag == "p":
            self.map["summary"] = text(); self.capture = None
        elif cap and cap[0] == "diag" and tag == "li":
            self.map["diagnostics"].append(text()); self.capture = None
        elif tag == "details" and self.in_diag:
            self.in_diag = False
        elif cap and cap[0] == "td" and tag == "td":
            value = text()
            key = ["verb", "template", "request", "handler"][self.td_index]
            if key == "handler":
                self.route["handler"] = None if value == "No handler" else value
            else:
                self.route[key] = value
            self.capture = None
        elif tag == "tr" and self.route is not None:
            self.map["routes"].append(self.route); self.route = None
        elif cap and cap[0] == "pspan" and tag == "span":
            self.summary_spans.append(text()); self.capture = None
            if len(self.summary_spans) == 3:
                self.project["relativePath"] = self.summary_spans[1]
                m = re.match(r"(\d+) types, slice root (.*)", self.summary_spans[2])
                self.project["typeCount"] = int(m.group(1))
                self.project["sliceRoot"] = m.group(2)
                del self.project["typeCountText"]
        elif cap and cap[0] == "tspan" and tag == "span":
            self.type_spans.append(text()); self.capture = None
        elif tag == "li" and self.type is not None:
            self.type["kind"], self.type["name"], self.type["location"] = (self.type_spans + ["", "", ""])[:3]
            self.slice["types"].append(self.type); self.type = None
        elif tag == "div" and self.slice is not None and self.type is None and self.stack and not any(a.get("data-qa") == "repo-explorer-slice" for _, a in self.stack):
            self.slice = None
        elif tag == "details" and self.project is not None and not self.in_diag:
            self.map["projects"].append(self.project); self.project = None; self.slice = None


def main():
    page, out = sys.argv[1], sys.argv[2]
    parser = PageParser()
    with open(page, encoding="utf-8") as f:
        parser.feed(f.read())
    m = parser.map
    s = re.match(r"(.*?): (\d+) projects, (\d+) types, (\d+) routes, loaded in ([\d,]+ ms)\.", m["summary"])
    m["source"], m["projectCount"], m["typeCount"], m["routeCount"], m["loadTime"] = s.group(1), int(s.group(2)), int(s.group(3)), int(s.group(4)), s.group(5)
    # Checks: the page's own counts match what was read row by row.
    assert len(m["projects"]) == m["projectCount"], (len(m["projects"]), m["projectCount"])
    assert sum(len(t) for p in m["projects"] for t in [[ty for sl in p["slices"] for ty in sl["types"]]]) == m["typeCount"]
    assert len(m["routes"]) == m["routeCount"], (len(m["routes"]), m["routeCount"])
    for p in m["projects"]:
        assert p["typeCount"] == sum(len(sl["types"]) for sl in p["slices"]), p["name"]
    # The user's home folder becomes ~, so the committed data names no local account.
    text = json.dumps(m, indent=1).replace(os.path.expanduser("~"), "~")
    with open(out, "w", encoding="utf-8") as f:
        f.write(text)
    print(f"{m['source']}: {m['projectCount']} projects, {m['typeCount']} types, {m['routeCount']} routes, {len(m['diagnostics'])} diagnostics, loaded in {m['loadTime']}")


main()
