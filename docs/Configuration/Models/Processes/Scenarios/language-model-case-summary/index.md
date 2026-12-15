---
layout: default
title: A Case Summary from the Language Model
nav_order: 27
parent: Scenarios
grand_parent: Processes
---

# A case summary from the language model

## What this teaches

One direct request to the language model from a process. The step *Ask for a summary* places the case key value, status
and priority in its prompt with tokens, asks for a JSON object, and the process branches on the urgency in the answer.
Where the model cannot be asked, the error path ends the process saying so.
See [Asking the language model from a process](../../DesignersGuide/index.md#asking-the-language-model-from-a-process).

## The demonstration data

Case key: `PRC-SNAPSHOT-1`. The process *Summarise a case with the language model* is in the library, and
`PRC-SNAPSHOT-1` is an open case to compare its answer with. No case event starts it and it is not offered for starting
by hand, because it needs the values the *Case created* event supplies and each run spends the language model budget. No
instance is in the demonstration data.

The library installs the process approved, with the Administrator account as the run-as user, which holds the permission
to use Ask Jooby. A case event is added by hand, as in the walkthrough.

## Who signs in

- `Administrator`

The demonstration users `Reviewer`, `Supervisor` and `Analyst` users have a password that nobody knows. Before signing
in as one of them, sign in as `Administrator`, open Administration, then Platform, then Security, then Users, choose the
user and choose Temporary password on the Sign-in tile; the one time password shown is the one to sign in with, and it
must be changed at the first sign-in (see
the [Analyst's guide](../../AnalystsGuide/index.md#trying-it-with-the-demonstration-data)).

## The steps

This table is generated from the documentation inside the process diagram itself, so it always matches the diagram that
runs.

<!-- steps:case-summary-by-language-model -->

| Step                    | Kind   | What happens                                                                                                                                                                                                                   |
|-------------------------|--------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Case created            | Start  | The Case created case event starts it, which supplies the case key value, status and priority.                                                                                                                                 |
| Read the case summary   | Jube   | Reads the summary of the case, so the facts on record when the request was made are kept with the process. (jube.tool.CaseSummaryGet)                                                                                          |
| Ask for a summary       | Jube   | Sends one request to the language model with the case key value, status and priority placed in it, and reads back a summary and an urgency. The model has no tools and sees only what the request holds. (jube.tool.LlmPrompt) |
| Urgent?                 | Choice | Decides from the urgency in the answer. High goes to a supervisor, and anything else keeps the summary and ends. Arrows: High to Read the urgent summary; Not high to Summary recorded.                                        |
| Read the urgent summary | Person | The language model judged this case urgent. Open the process instance, read the summary under its variables, check it against the case itself before acting on it, then press Done.                                            |
| Summary recorded        | End    | The summary is kept with the process and nothing more is asked of anyone.                                                                                                                                                      |
| Urgent summary read     | End    | A supervisor read the urgent summary.                                                                                                                                                                                          |

<!-- /steps -->

## Walkthrough

1. Sign in as `Administrator`.
2. Open **Administration**, then **Processes**, then **Process definitions**, and open *Summarise a case with the
   language model*. Select *Ask for a summary* and read the prompt and the values for its tokens.
3. Choose **Try it**. Type a sample answer for *Ask for a summary* such as
   `{"summary": "A new case.", "urgency": "high"}` and run it: the path goes to *Read the urgent summary*. Nothing is
   asked of the model.
4. Open **Models**, open the model, its Cases Workflows card and the workflow, open **Case events** and add one on *Case
   created* that starts this process.
5. Create a case in the workflow. With Ask Jooby enabled the answer is saved within a minute and an urgent one becomes a
   task; without it the process ends as *No summary could be written*.
6. Delete the case event again, so later cases do not spend the budget.

{% comment %}SHOT id=scenario-language-model-case-summary-needs-action
     route=/cases
     steps=none
     frame=section:Needs your action
     state=the Cases page with the Needs your action panel listing the task to read an urgent summary, with the case key as a link and its due time
     conveys=an urgent answer from the model becomes work for a person
     alt=The Needs your action panel on the Cases page listing the task to read an urgent summary with its case key as a link and its due time{% endcomment %}

What you will see: An instance with the outcome *Summary recorded*, *Urgent summary read* or *No summary could be
written*.

## What to look at afterwards

- **Process instances**: the instance and its variables `ask_answer`, `ask_result_summary`, `ask_result_urgency` and
  `ask_llmStatus`.
- The Ask Jooby run behind the step is listed under the instance and on the Ask Jooby conversations page.

{% comment %}SHOT id=scenario-language-model-case-summary-instances
     route=/administration/processes/instances
     steps=none
     frame=page
     state=the Process instances page filtered to the process of this scenario, listing its instance with the case key, state, step, who it waits on, age and due time
     conveys=every instance of the scenario is found, and its progress read, on the Process instances page
     alt=The Process instances page listing the instance of this scenario with its case key, state, current step and who it waits on{% endcomment %}

## How to reset

Delete the case event added in the walkthrough.
