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
    "case-workflows": "Conversation history, about case workflows",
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
    scripted = [c for c in captures if c["mode"] == "scripted"]
    live = [c for c in captures if c["mode"] == "live"]
    lines.append("## How honest they are\n")
    lines.append("The conversations fall into two groups and they are never mixed. The **scripted** group (%d) are real turns on the real turn path, with the real tools reading the real demonstration data, the real plan, delegation, stop reason, health grading and records. What is scripted is the model: its replies came from a script written for the golden ask and were not produced by a language model, and the answer text quotes the real tool results. The **live** group (%d) were produced by a language model through the configured endpoint, with the same real tools and data; their wording, tool choices and effort are what the model actually did. The mode of each is recorded in the `AskJoobySeedProvenance` table, and the note on it says the same.\n" % (len(scripted), len(live)))
    lines.append("The documentation corpus the answers were grounded in was not up to date when these were captured, and the corpus build is recorded beside each as **RagBuild**. After the corpus is rebuilt the golden asks are run live again, the seeds whose build differs are captured again and a new migration replaces them (see [Capturing a conversation as a seed](SeedCapture.md)). Treat any answer that depends on documentation as possibly stale until then.\n")
    for title, group in (("The scripted conversations", scripted), ("The live conversations", live)):
        lines.append("## %s\n" % title)
        lines.append("| Seed key | Area | Where to find it | What it shows | Ask | Tools | Delegations | Grade | Effort | Mode | RagBuild |")
        lines.append("|----------|------|------------------|---------------|-----|-------|-------------|-------|--------|------|----------|")
        for c in group:
            root = next(r for r in c["runs"] if r["ParentAskJoobyRunId"] is None)
            ask = next(m["Content"] for m in c["messages"] if m["RoleId"] == 1)
            ask = ask if len(ask) < 110 else ask[:107] + "..."
            tools = sorted({t["ToolName"] for t in c["toolCalls"] if t["ToolName"] != "WritePlan"})
            deleg = sum(1 for t in c["toolCalls"] if t["ToolName"] == "SpawnAgent")
            lines.append("| `%s` | %s | %s | %s | %s | %s | %d | %s | %s | %s | `%s` |" % (
                c["seedKey"], c["area"], PLACE.get(c["area"], c["area"]), c["title"].replace("|", "/")[:110], ask.replace("|", "/"),
                ", ".join("`%s`" % t for t in tools) or "none", deleg,
                HEALTH.get(root.get("PeakHealthLevelId"), "not graded"), EFFORT.get(root.get("PeakHealthEffortId"), "not graded"),
                c["mode"], c["ragBuild"]))
        lines.append("")
    lines.append("\n## Two linked to a process\n")
    lines.append("`process.platform-health-review.waiting.r1` and `process.platform-health-review.completed.r1` are the agent step of the *Platform health review* process, captured as the governed turn a step would run. The seeder `AskJoobyHealthReviewSeeder` runs on the first boot after the process library is installed and adds one process instance for each, on the cases `SMK-CL-ALL-OPEN-01` (waiting at *Review the platform summary*) and `SMK-CL-ALL-DONE-01` (ended as *No action needed*), and sets `ProcessInstanceId` on the run so the runs monitor links to the instance and the instance page links back. These two instances are records only: they were not started in the process engine, so the waiting one has no task a person can complete, and it carries no due time so it never shows as overdue. To walk the process for real, start it from a case as in [Walk through of an Ask Jooby process step](WalkThrough.md).\n")
    lines.append("The evidence in these two is read with SQL from the archiver and case creation warning tables, not from the process engine tools, because they were captured before the step was changed. The step now names the Process Observer agent, which reads the process engine's status and task backlog for the tenant, and a process agent step is handed to its agent directly; gaps G-10 and G-13 in [Capabilities](Capabilities.md) are closed. The live captures `live.ga-024` and `live.ga-025` are that step run by a language model.\n")
    lines.append("## One to open for effort\n")
    lines.append("`cases.explain-held-decision.r1` asks one question about a decision held for approval. In this scripted capture, reaching the one tool that answers it takes three hand-overs, from the root to the workflow desk, to its definition supervisor and to the process specialist, and the turn is graded **Watching** and **Heavy** for it although it did nothing wrong. It is the clearest example in the set of what the effort grade counts. Live, the same ask is now routed straight to the process specialist (see [Tuning](Tuning.md)), so the three hand-overs no longer happen.\n")
    open(OUT, "w", encoding="utf-8").write("\n".join(lines) + "\n")
    print("wrote", OUT, len(captures))


if __name__ == "__main__":
    main()
