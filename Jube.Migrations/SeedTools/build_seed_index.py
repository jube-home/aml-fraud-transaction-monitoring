#!/usr/bin/env python3
import glob
import json
import os

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "docs", "AskJooby", "SeededConversations.md")
HEALTH = {1: "On track", 2: "Watching", 3: "Off track"}
EFFORT = {1: "Proportionate", 2: "Heavy", 3: "Extreme"}
STOP = {1: "Completed", 2: "Soft steer", 3: "Iteration cap", 15: "User stopped", 16: "Drift"}
PLACE = {
    "cases": "Conversation history, about cases",
    "models": "Conversation history, about models",
    "processes": "Conversation history, about processes; also linked from the runs monitor",
    "sanctions": "Conversation history, about sanctions",
    "visualisation": "Conversation history, about charts",
    "graph": "Conversation history, about the graph",
    "administration": "Conversation history, about administration",
    "settings": "Conversation history, about settings",
    "ask-jooby": "Conversation history, about tuning; the turns are on the runs monitor",
}


def main():
    captures = [json.load(open(p, encoding="utf-8")) for p in sorted(glob.glob(os.path.join(ROOT, "Jube.Migrations", "SeedTools", "captures", "*.json")))]
    lines = []
    lines.append("---\nlayout: default\ntitle: Seeded conversations\nnav_order: 24\nparent: Ask Jooby\n---\n")
    lines.append("# Seeded conversations\n")
    lines.append("## What these are\n")
    lines.append("The demonstration tenant ships with a set of Ask Jooby conversations, grouped by the area of the platform each is about and tied to demonstration data that is already there. They appear in the Administrator's conversation history and their turns on the runs monitor; the product has no per-page conversation shelf, so the area is the seed's label rather than a screen it appears on. They are training material: each shows a good habit, such as writing a plan before acting, delegating only where the plan asks for it, looking at evidence before answering, saying plainly what cannot be done and pointing at the page where the person acts. Open one from the conversation history as the Administrator, then open the same turn on the runs monitor to see its plan, tool calls, delegations, stop reason and health grade.\n")
    lines.append("## How honest they are\n")
    lines.append("Every conversation below is **scripted**. The turn is a real turn: the real turn path, the real tools reading the real demonstration data, the real plan, delegation, stop reason, health grading and records. What is scripted is the model: its replies came from a script written for the golden ask and were not produced by a live language model, and the answer text quotes the real tool results. No conversation here was produced by a live model or by a stub endpoint, because none was configured when they were captured. The mode of each is recorded in the `AskJoobySeedProvenance` table, and the note on it says the same.\n")
    lines.append("The documentation corpus the answers were grounded in was not up to date when these were captured, and the corpus build is recorded beside each as **RagBuild**. After the corpus is rebuilt the golden asks are run live, the seeds whose build differs are captured again and a new migration replaces them (see [Capturing a conversation as a seed](SeedCapture.md)). Treat any answer that depends on documentation, and the two that search it, as possibly stale until then.\n")
    lines.append("## The conversations\n")
    lines.append("| Seed key | Area | Where to find it | What it shows | Ask | Tools | Delegations | Grade | Effort | Mode | RagBuild |")
    lines.append("|----------|------|------------------|---------------|-----|-------|-------------|-------|--------|------|----------|")
    for c in captures:
        root = next(r for r in c["runs"] if r["ParentAskJoobyRunId"] is None)
        ask = next(m["Content"] for m in c["messages"] if m["RoleId"] == 1)
        ask = ask if len(ask) < 110 else ask[:107] + "..."
        tools = sorted({t["ToolName"] for t in c["toolCalls"] if t["ToolName"] != "WritePlan"})
        deleg = sum(1 for t in c["toolCalls"] if t["ToolName"] == "SpawnAgent")
        lines.append("| `%s` | %s | %s | %s | %s | %s | %d | %s | %s | %s | `%s` |" % (
            c["seedKey"], c["area"], PLACE.get(c["area"], c["area"]), c["title"], ask.replace("|", "/"),
            ", ".join("`%s`" % t for t in tools) or "none", deleg,
            HEALTH.get(root.get("PeakHealthLevelId"), "not graded"), EFFORT.get(root.get("PeakHealthEffortId"), "not graded"),
            c["mode"], c["ragBuild"]))
    lines.append("\n## Two linked to a process\n")
    lines.append("`process.platform-health-review.waiting.r1` and `process.platform-health-review.completed.r1` are the agent step of the *Platform health review* process, captured as the governed turn a step would run. The seeder `AskJoobyHealthReviewSeeder` runs on the first boot after the process library is installed and adds one process instance for each, on the cases `SMK-CL-ALL-OPEN-01` (waiting at *Review the platform summary*) and `SMK-CL-ALL-DONE-01` (ended as *No action needed*), and sets `ProcessInstanceId` on the run so the runs monitor links to the instance and the instance page links back. These two instances are records only: they were not started in the process engine, so the waiting one has no task a person can complete, and it carries no due time so it never shows as overdue. To walk the process for real, start it from a case as in [Walk through of an Ask Jooby process step](WalkThrough.md).\n")
    lines.append("The evidence in these two is read with SQL from the archiver and case creation warning tables, not from the process engine tools. The tool harness used to capture them could not bind the process tools, and the real step has a problem of its own: its prompt names Platform Ops, which does not answer about the process engine, and whose infrastructure tools are limited to the landlord. That is gap G-13 in [Capabilities](Capabilities.md).\n")
    lines.append("## One to open for effort\n")
    lines.append("`cases.explain-held-decision.r1` asks one question about a decision held for approval. Reaching the one tool that answers it takes three hand-overs, from the root to the workflow desk, to its definition supervisor and to the process specialist, and the turn is graded **Watching** and **Heavy** for it although it did nothing wrong. It is the clearest example in the set of what the effort grade counts, and the reason the recommended setting for specialists over plan in [Tuning](Tuning.md) is raised.\n")
    open(OUT, "w", encoding="utf-8").write("\n".join(lines) + "\n")
    print("wrote", OUT, len(captures))


if __name__ == "__main__":
    main()
