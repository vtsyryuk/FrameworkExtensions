"""Update the README status block using OpenCover data from the tested build."""
import os
from datetime import datetime, timezone
from pathlib import Path
from xml.etree import ElementTree

START = "<!-- ci-status:start -->"
END = "<!-- ci-status:end -->"


def percent(covered, total):
    return f"{100 * covered / total:.2f}%" if total else "N/A"


def coverage(report):
    if not report.is_file():
        return "N/A", "N/A"

    root = ElementTree.parse(report).getroot()
    lines = {}
    for module in root.findall("./Modules/Module"):
        files = {item.attrib["uid"]: item.attrib["fullPath"]
                 for item in module.findall("./Files/File")}
        for point in module.findall(".//SequencePoint"):
            path = files.get(point.get("fileid"))
            if path:
                key = path, point.attrib["sl"]
                lines[key] = lines.get(key, False) or int(point.attrib["vc"]) > 0

    summary = root.find("Summary")
    branches = percent(int(summary.attrib["visitedBranchPoints"]),
                       int(summary.attrib["numBranchPoints"]))
    return percent(sum(lines.values()), len(lines)), branches


def main():
    readme = Path("README.md")
    original = readme.read_text(encoding="utf-8")
    if original.count(START) != 1 or original.count(END) != 1:
        raise SystemExit("README must contain one CI status block.")
    before, remainder = original.split(START)
    _, after = remainder.split(END)
    line, branch = coverage(Path("build/coverage.xml"))
    status = "✅ Passing" if os.environ["BUILD_RESULT"] == "success" else "❌ Failing"
    run = f"{os.environ['GITHUB_SERVER_URL']}/{os.environ['GITHUB_REPOSITORY']}/actions/runs/{os.environ['GITHUB_RUN_ID']}"
    stamp = datetime.now(timezone.utc).strftime("%Y-%m-%d %H:%M UTC")
    block = "\n".join([
        START,
        "## CI Status",
        "",
        "| Build | Line Coverage | Branch Coverage | Instruction Coverage | Workflow Run |",
        "| --- | ---: | ---: | ---: | --- |",
        f"| {status} | {line} | {branch} | N/A | [#{os.environ['GITHUB_RUN_NUMBER']}]({run}) |",
        "",
        f"Last updated from `{os.environ['GITHUB_REF_NAME']}` at {stamp} for commit `{os.environ['GITHUB_SHA'][:7]}`.",
        END,
    ])
    readme.write_text(before + block + after, encoding="utf-8")


if __name__ == "__main__":
    main()
