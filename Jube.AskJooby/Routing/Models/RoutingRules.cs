/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Text.RegularExpressions;

namespace Jube.AskJooby.Routing.Models
{
    public static partial class RoutingRules
    {
        public const double EmbeddingConfidenceThreshold = 0.80;

        public static readonly IReadOnlyList<RoutingRule> All =
        [
            new(
                "model-admin",
                [],
                [
                    "Show me an entity analysis model",
                    "What activation rules are configured",
                    "Add a gateway rule that blocks transactions over ten thousand",
                    "How is the request payload mapped for this model",
                    "Set up a TTL counter on card number",
                    "What abstraction rules does the fraud model have",
                    "Who changed the structuring rule last week and what did it say before",
                    "Unlock the fraud model so I can edit it",
                    "Save a threshold of 9500 as a shadow copy of the structuring rule"
                ],
                "Authoring Jube's own rule-based detection model (an entity analysis model) and the " +
                "material it is built from: the request payload contract and XPath mapping, abstraction " +
                "rules and calculations, gateway and activation rules, TTL counters and aggregations. " +
                "Anything about what a RULE-BASED detection model IS or how it DECIDES. NOT a statistical " +
                "or machine-learning model fitted from data -- building, training or fitting a classifier, " +
                "regressor, clusterer or anomaly detector (logistic regression, decision tree, random " +
                "forest, neural network, k-means and the like) belongs to model-risk even when the caller " +
                "calls it a \"model\". Also the saved versions of any of these, who changed them and what they " +
                "said before, unlocking a locked model, and saving a tuned threshold as a Shadow rule."),

            new(
                "model-risk",
                [],
                [
                    "How well is the model performing",
                    "Run an exhaustive search on this model",
                    "Why did the model score this transaction so highly",
                    "Show me the backtest results",
                    "What variables matter most in the promoted model",
                    "Set up an HTTP adaptation endpoint",
                    "Make me a logistic regression model using this dataset",
                    "Build a classifier from this data",
                    "Train a decision tree on these columns",
                    "Fit a clustering model over this demo dataset",
                    "Which models have no governance statement",
                    "Who is accountable for this model and when is it next reviewed",
                    "What did this Svirfd IP entry say before it was changed"
                ],
                "Building, training, validating, promoting and explaining a STATISTICAL OR " +
                "MACHINE-LEARNING model fitted from a dataset: Exhaustive search, and Advanced Analytics " +
                "(logistic regression, decision trees, random forests, neural networks, k-means and other " +
                "clustering, anomaly detection, and more), plus backtesting, model performance and " +
                "sensitivity, variable importance, integrity checks and HTTP adaptation. Anything about " +
                "MAKING a model out of data, or whether a model is any GOOD, rather than Jube's own " +
                "rule-based detection model. Also the governance statement of any model: owner, intended " +
                "purpose, risk tier and human oversight."),

            new(
                "model-support",
                [],
                [
                    "Add a value to the high risk countries list",
                    "What dictionaries are defined",
                    "Reprocess the archive against this rule",
                    "Suppress alerts for this account",
                    "Upload a CSV into a list"
                ],
                "The lookup and operational scaffolding a detection model leans on: lists and list values, " +
                "dictionaries and key value pairs, suppressions and overrides, reprocessing, and the " +
                "configuration navigation tree."),

            new(
                "case-analyst",
                [],
                [
                    "Show me the open cases",
                    "What is on case 4432",
                    "Add a note to this case",
                    "Which alerts fired overnight",
                    "Did this name hit the sanctions list",
                    "Attach this document to the case",
                    "Who is holding the most cases",
                    "Break the stale lock on this case",
                    "Reassign this case to another analyst",
                    "Give me a narrative for this case",
                    "Summarise this case for me",
                    "Write up what happened on this case",
                    "Who else used this device",
                    "Show me the network around this account",
                    "Which money-flow patterns did the detectors find this week",
                    "Follow the money out of this account",
                    "Is there a path between these two accounts",
                    "Add a graph recall entity to this model so rules can read Graph.AccountId",
                    "Link this case to the other open case on the same account",
                    "Start a suspicious activity report on this case",
                    "Which suppression requests are still waiting for approval",
                    "Close these twenty cases with the same reason",
                    "Put this case under legal hold",
                    "Which entity risk ratings are due for review",
                    "Replay the triage prompt over last month's closed cases"
                ],
                "Working live alert and case material as an investigator would: individual cases, their " +
                "notes, files, events and transaction journal, the activation watcher, and sanctions " +
                "screening results; also what people record about a case: links to related cases, the analyst's " +
                "own assessment and quality review, regulatory reports and the FIU's feedback, suppression " +
                "requests, legal hold, bulk closing and reassignment, entity risk ratings and sanction " +
                "exemptions, and replays of the triage prompt. Fixing a case narrative version and authorising " +
                "its refresh are acts only a person can perform on the case page. The case CONTENT, not the " +
                "rules that shape case behaviour."),

            new(
                "case-workflow-admin",
                [],
                [
                    "Add a new case status",
                    "Change which role can see this case filter",
                    "Set up a graph registry with a shares device edge",
                    "Which report keys can a graph edge use",
                    "Set up a form on the case workflow",
                    "Define a macro for investigators",
                    "How is case routing configured",
                    "Which processes are in the catalogue",
                    "Show me the running process instances for this case",
                    "Which process tasks are waiting for someone",
                    "Why is this process instance stuck",
                    "Is the process engine healthy",
                    "Which versions of the payment hold process are approved",
                    "What starts a process when a case is closed",
                    "Is the process definition waiting for approval",
                    "Cancel this process instance and say why",
                    "Retry the incident on this process instance",
                    "Which working days are process deadlines counted in",
                    "Offer the payment hold process on this status",
                    "Rehearse this process on last month's cases before I submit it",
                    "Show me the process map for the payment hold case workflow",
                    "Which of these cases have a process running and which are waiting on me",
                    "Who changed this case status and what did it look like before"
                ],
                "The definitions that SHAPE how cases behave, rather than the cases themselves: case " +
                "workflows, statuses, routing filters, XPath extraction, forms, actions, macros and the role " +
                "grants over each. Also the BPMN processes and DMN decision tables that run beside cases: the " +
                "process catalogue, its versions and their approval, the hooks and bindings that start a " +
                "process, started process instances, the tasks they leave waiting for people, and the process " +
                "engine's own health, backlog and stuck instances. Anything about a PROCESS, a process " +
                "INSTANCE or a process TASK belongs here, not to platform-ops, even when it mentions the " +
                "engine or something stuck. Also designing and recovering them: submitting or retiring a " +
                "definition, hooks and bindings, the processes offered on a status, the working calendar, a " +
                "dry run or backtest, and cancelling or retrying an instance. Also the process map: what starts " +
                "which process on a model, case workflow, status, form, macro, action or hook, and which cases " +
                "have a process running. Also the saved versions of any " +
                "case workflow definition, who changed it and what it said before."),

            new(
                "data-analyst",
                [],
                [
                    "Build me a dashboard",
                    "What visualisations exist",
                    "Add a datasource to this report",
                    "Change the parameters on this visualisation",
                    "Chart activations by day",
                    "Is the SQL on this datasource valid",
                    "What did this visualisation look like before the last change"
                ],
                "The visualisation registry: dashboards and reports, their datasources, series and " +
                "parameters, and the role grants over them. Also checking a datasource's SQL without running it, and " +
                "the saved versions of a visualisation, datasource or parameter."),

            new(
                "access-admin",
                [],
                [
                    "Add a new user",
                    "What permissions does this role have",
                    "Create an API key",
                    "Which tenant is this user in",
                    "Lock this account out",
                    "Who can see the preservation page",
                    "What would erasing this customer's data meet",
                    "Ask for the data subject request ACC-1 to be erased",
                    "How big would an export of our configuration be",
                    "Who changed this role's permissions and when"
                ],
                "Identity and access: users, roles, permissions, API keys, tenancy and user observability, and " +
                "the erasure requests for a data subject. Also what an export of the tenant's configuration would " +
                "carry, and the saved versions of a user, role, role permission or tenant, who changed it and when."),

            new(
                "platform-ops",
                [],
                [
                    "Is the database healthy",
                    "Why is the engine slow",
                    "Check RESP",
                    "Show me the Postgres connection count",
                    "Is Patroni failing over",
                    "What do the logs say about errors in the last hour",
                    "How many transactions is the engine processing",
                    "How many transactions are dead in the inbound queue",
                    "Put the dead queue rows back to be retried"
                ],
                "The operational health of the platform itself: Postgres, RESP, etcd and Patroni, Docker and " +
                "the overlay network, OpenTelemetry, logs, and engine throughput counters of the transaction " +
                "detection engine, including the inbound transaction queue and its dead rows. Infrastructure, not " +
                "configuration. NOT the BPMN process engine's " +
                "processes, instances, tasks or definitions, which belong to case-workflow-admin."),

            new(
                "calculation-desk",
                [],
                [
                    "How many business days between 3 March and 28 March",
                    "Is GB29NWBK60161331926819 a valid IBAN",
                    "What is 9,850 as a percentage of the 10,000 threshold",
                    "How fast would someone have to travel between these two card uses",
                    "How similar are the names Mohammed Al-Rashid and Muhammad Alrashid",
                    "What time was 14:05 UTC in Singapore",
                    "Convert 1999 minor units of KWD to an amount",
                    "Decode this Base64 string",
                    "What day of the week was 17 August 2026",
                    "Which of these names are in both lists",
                    "How far below a 10,000 threshold are deposits of 9,900, 9,850 and 9,950",
                    "What is 10,000 minus 9,850",
                    "Add up 1,200, 3,450 and 980",
                    "What is 15 percent of 24,000",
                    "What do these payments come to in total",
                    "Someone paid in several amounts this month, what is the sum",
                    "What is the difference between 12,400 and 9,975",
                    "Multiply 1,250 by 12",
                    "Divide 48,000 by 365"
                ],
                "Arithmetic and exact calculation of any kind over values the caller has already given or that are "
                + "already in the conversation: adding, subtracting, multiplying, dividing, differences and shortfalls "
                + "against a threshold, dates and time zones, money and thresholds, percentages and rounding, check "
                + "digits, distances, name similarity and text transformations. When every figure needed is stated in "
                + "the question itself, it belongs here whatever the figures are called (deposits, payments, "
                + "transactions, balances, limits): nothing has to be looked up, so choose this and never general. "
                + "NOT a question that first needs a case, a model, a transaction, a list or any other platform "
                + "record to be looked up: that belongs to the domain that owns the record, even when it ends in "
                + "arithmetic. NOT statistics over a series or model evaluation, which belong to case-analyst and "
                + "model-risk."),

            new(
                "assistant-admin",
                [],
                [
                    "What conversations have I had with you",
                    "Clear what you remember about me",
                    "Re-index the documentation",
                    "What is in your retrieval corpus",
                    "Can this model run Ask Jooby",
                    "Which model should we use on a 16 GB card",
                    "Compare the last two model benchmarks"
                ],
                "The assistant's own stored conversations, memories and retrieval corpus, and the compatibility check " +
                "and benchmark of the models it can run on. Only when the " +
                "subject is Jooby itself, never ordinary Jube configuration."),

            new(
                "researcher",
                [Researcher()],
                [
                    "Look up what the documentation says about abstraction rules",
                    "Research how TTL counters work in Jube",
                    "Find out what the Pasture has on sanctions list matching",
                    "Dig into how activation rules relate to gateway rules"
                ],
                "Only when the task explicitly asks to look something up or research a topic in " +
                "Jube's own documentation or knowledge base, as a self-contained question with no " +
                "further context needed. A general question that can be answered directly, or one " +
                "that is really about doing something (not finding something out), is NOT this.")
        ];

        [GeneratedRegex(
            @"\b(look up|research|find out|dig into)\b|what does (the )?(pasture|documentation|docs) say",
            RegexOptions.IgnoreCase)]
        private static partial Regex Researcher();
    }
}