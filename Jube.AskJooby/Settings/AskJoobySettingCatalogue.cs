/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Jube.AskJooby.Settings.Models;

namespace Jube.AskJooby.Settings
{
    public static class AskJoobySettingCatalogue
    {
        private const string Introduced = "Run management A2";

        public static IReadOnlyList<AskJoobySettingDefinition> All { get; } =
        [
            Limit("AskJoobyRootWallClockSeconds", "600", 10, 3600, "seconds",
                "Time allowed for one run",
                "The longest a single message may take, from the moment it is accepted until its answer is complete, counting the whole tree of specialists it sends out. At 70 percent of this the run is steered to wrap up; at the limit it stops and answers from the evidence gathered so far. Raise it only for analytics runs that legitimately train or query for minutes; lower it to make a wandering run give up sooner."),
            Limit("AskJoobyRootIdleSeconds", "180", 5, 1800, "seconds",
                "Silence allowed from the main agent",
                "How long the main agent may go without producing any output (text, a tool call or a result) before the run is stopped as hung. A healthy model call returns in seconds, so this catches a stalled provider rather than slow work. Keep it above the slowest single tool call you expect."),
            Limit("AskJoobyMaxModelCallsPerTurn", "150", 1, 1000, "calls",
                "Model calls allowed per run",
                "The total number of calls to the language model, across the main agent and every specialist, that one run may make. Each tool result is followed by another model call, so this is the cleanest measure of how long a run has been going round in circles. Ordinary runs use 5 to 30."),
            Limit("AskJoobyMaxToolCallsPerTurn", "120", 1, 1000, "calls",
                "Tool calls allowed per run",
                "The total number of tool calls across the whole run. A run that approaches this is almost always searching without converging. Lowering it makes Jooby commit to an answer earlier; raising it lets large investigations run further."),
            Limit("AskJoobyMaxAgentsPerTurn", "24", 1, 200, "specialists",
                "Specialists that may be sent out per run",
                "How many specialist agents the run may start in total. Each one is a separate conversation with the model, so a high count is both slow and costly. Most questions need 0 to 3."),
            Limit("AskJoobyWrapUpSeconds", "45", 5, 300, "seconds",
                "Time allowed for a stop to wrap up",
                "When a run is stopped, by the user pressing Stop or by an administrator, Jooby is given this long to write a short answer from the evidence so far. If the model has not answered in time, a summary is built from the record without the model, so a stop always ends quickly. A second Stop forces it at once."),
            Limit("AskJoobyStopPollSeconds", "2", 1, 30, "seconds",
                "How often a running run checks for a stop or a steer",
                "How often, in seconds, the server running a run looks for a stop or for guidance sent from another server. Where the service change bus is available the check also happens at once when a stop is sent, so this is the fallback. Lower values react faster and cost one small query per live run per interval."),
            Limit("AskJoobyMaxHandBacksPerTurn", "6", 1, 50, "hand backs",
                "Hand backs allowed per run",
                "How many times specialists may hand the question back because it is not theirs. Repeated hand backs mean the routing and the question disagree, and bouncing between agents never converges."),
            Limit("AskJoobyTurnSoftLimitPercent", "70", 1, 99, "percent",
                "Point at which a run is steered to finish",
                "The share of any run limit at which Jooby is told, once, to stop gathering and answer. It gives the model a chance to finish gracefully before the hard stop. Lower values steer earlier and keep runs tighter."),
            Limit("AskJoobyLoopRepeatThreshold", "3", 2, 20, "repeats",
                "Identical calls tolerated",
                "How many times the same tool may be called with the same arguments before the run is treated as looping and steered to answer. Two is aggressive; above 5 a stuck model repeats itself for a long time."),
            Limit("AskJoobyMaxSpawnDepth", "4", 1, 8, "levels",
                "Depth of specialists calling specialists",
                "How many levels deep a specialist may delegate to another specialist. Each level multiplies the cost of a wrong step. Four allows main agent, specialist, sub specialist and leaf."),
            Limit("AskJoobyMaxIterationsPerRequest", "40", 1, 200, "iterations",
                "Reasoning iterations for the main agent",
                "The most model and tool iterations the main agent may run inside one request before it is cut off. It is a second line of defence behind the per run call limits."),
            Limit("AskJoobyMaxIterationsPerChildRequest", "25", 1, 200, "iterations",
                "Reasoning iterations for a specialist",
                "The most iterations a specialist may run for a single task. Specialists have a narrower job than the main agent, so the allowance is smaller."),
            Limit("AskJoobyMaxFanOut", "8", 1, 32, "specialists",
                "Specialists started in one step",
                "The most specialists that may be started together in a single parallel step. Above 8 the results are hard to merge and cost rises quickly."),
            Limit("AskJoobyAgentIdleTimeoutSeconds", "360", 10, 3600, "seconds",
                "Silence allowed from a specialist",
                "How long a specialist may go without producing output before it is stopped and the main agent is told it went silent. Specialists run long analytics, so this is much larger than the main agent's silence limit."),
            Limit("AskJoobyTurnTokenBudget", "10000000", 10000, 1000000000, "tokens",
                "Tokens allowed per run",
                "The weighted token total, input and output across every model call in the run, after which it is stopped. Cached input counts at the weight below, so a run that reuses a large prompt prefix is cheap to run. This is a cost ceiling, not a quality control."),
            Limit("AskJoobyAgentTokenBudget", "2000000", 10000, 1000000000, "tokens",
                "Tokens allowed per specialist",
                "The same token ceiling applied to a single specialist, so one specialist cannot spend the whole run's budget."),
            Limit("AskJoobyAutomatedMaxModelCallsPerTurn", "20", 1, 1000, "calls",
                "Model calls allowed per automated run",
                "The total number of calls to the language model that one run started by a background job or a process step may make: a case narrative, a case triage recommendation or an agent step. It replaces the per run limit for those runs whenever it is the lower of the two, because the job repeats for every case and nobody is waiting on a long investigation."),
            Limit("AskJoobyAutomatedTurnTokenBudget", "500000", 10000, 1000000000, "tokens",
                "Tokens allowed per automated run",
                "The weighted token total after which a run started by a background job or a process step is stopped. It replaces the per run token budget for those runs whenever it is the lower of the two."),
            Limit("AskJoobyAutomatedDailyTokenBudget", "5000000", 10000, 1000000000, "tokens",
                "Tokens allowed per day for automated runs",
                "The weighted token total that case narratives, case triage and process agent steps may each spend for one tenant in any 24 hours. Once one of them has spent it, no further run of that kind is started until earlier spend falls out of the 24 hours. It applies when AskJoobyAutomatedDailyBudgetMeasure is Tokens, and also when the measure is Cost but no cost has been recorded."),
            LimitReal("AskJoobyAutomatedDailyCostBudget", "5", 1, 1000000, "cost",
                "Cost allowed per day for automated runs",
                "The cost, in the currency of the configured fees, that case narratives, case triage and process agent steps may each run up for one tenant in any 24 hours. It applies when AskJoobyAutomatedDailyBudgetMeasure is Cost, and needs the cost banner on and a fee configured for the model, because that is what records cost."),
            Limit("AskJoobyMaxOutputTokens", "12288", 256, 200000, "tokens",
                "Longest single model reply",
                "The most tokens the model may write in one reply. A reply that reaches it is cut off mid sentence and the run notes a length stop, so keep it comfortably above the longest report you expect."),
            Fixed("AskJoobyCachedTokenBudgetWeight", AskJoobySettingCategory.TurnLimits, "0.1", 0, 1, "ratio",
                "Weight of cached input in the token budget",
                "How much a cached input token counts against the token budgets compared with a fresh one. At 0.1 a cached token costs a tenth. Setting 1 makes the budget count raw tokens, which is the conservative choice if your provider does not discount cached input."),
            Flag("AskJoobySteerBeforeFirstSpawn", AskJoobySettingCategory.TurnLimits, "True", AskJoobyOverrideMode.LandlordOnly,
                "Steer toward the retrieved answer before sending out specialists",
                "When True, if the main agent has already retrieved documentation that appears to answer the question and tries to send a specialist out anyway, it is told once to answer from what it has. It guards against delegating a question that retrieval has already settled."),
            Fixed("AskJoobyPlanMode", AskJoobySettingCategory.TurnLimits, "1", 0, 2, "mode",
                "Whether a run must write a plan first",
                "0 off, 1 advisory, 2 required. Advisory asks the main agent to write a short plan before a run that will make several calls or hand work over, and only counts the runs where it did not. Required refuses the first handover, or the third tool call, until a plan exists, once per run. Off stops asking for a plan and stops reminding the agent of it; sending specialists to several stables at once still needs one."),
            Limit("AskJoobyMaxReplansPerTurn", "2", 1, 10, "changes",
                "Times the plan may be changed per run",
                "How many times the main agent may change the steps of its plan during one run. Marking steps done does not count; adding, removing or rewording steps does. A change beyond this is refused with a reminder of the step the agent is on, so a run cannot keep rewriting its own goal."),
            Limit("AskJoobyPlanMaxSteps", "8", 1, 20, "steps",
                "Steps allowed in a plan",
                "The most steps a plan may have. A long plan is a sign the question is being split too finely; eight covers every ordinary run."),
            Fixed("AskJoobyAnchorMode", AskJoobySettingCategory.TurnLimits, "2", 0, 2, "mode",
                "Reminding the agent of the request during a run",
                "0 off, 1 only after a specialist reports, 2 on the schedule below as well. The reminder is added to the end of what the model reads for that call only, is never saved, and leaves the cached start of the prompt alone. It restates the request, the plan with each step marked, and the calls used so far. It is never added for an agent that has no plan or for a run that needs only one call."),
            Limit("AskJoobyMaxSpawnsPerAgent", "6", 1, 50, "specialists",
                "Specialists one agent may send out per run",
                "How many specialists any one agent, the main agent or a specialist itself, may start during one run. A request beyond this is refused with a reminder to answer from the reports already received, and the run carries on. It is the per agent counterpart of the whole run limit above, and it stops a single agent from sending out specialist after specialist when the first few answers were enough."),
            Fixed("AskJoobyDuplicateSpawnOverlap", AskJoobySettingCategory.TurnLimits, "0.8", 0.5m, 1m, "fraction",
                "How alike two tasks must be to count as the same",
                "Before a specialist is sent out, its task is compared with the tasks already given to the same kind of specialist this run, word by word after lower casing and dropping punctuation, as the share of words the two have in common out of all the words either uses. At or above this share the specialist is not sent again: the caller is told it already reported, and shown the start of that report. 1 means only identical wording counts; lower values catch looser rewordings and risk refusing a genuinely different task."),
            Tenant("AskJoobyAnchorEveryModelCalls", AskJoobySettingCategory.TurnLimits, "4", 1, 50, "calls",
                "Model calls between reminders",
                "Once a plan exists the reminder is added after the first tool results, after every specialist's report, straight after guidance arrives, and then once every this many model calls. Smaller numbers keep the request fresher and cost a few more tokens."),
            Tenant("AskJoobyAnchorMaxAskCharacters", AskJoobySettingCategory.TurnLimits, "600", 100, 4000, "characters",
                "Longest request quoted in a reminder",
                "The caller's request is quoted word for word in each reminder up to this many characters, then cut. Longer quotes cost more every time a reminder is added."),
            Tenant("AskJoobyChildAskCharacters", AskJoobySettingCategory.TurnLimits, "800", 100, 4000, "characters",
                "Longest request passed to a specialist",
                "When the main agent sends a specialist out, the caller's original request is passed along word for word, up to this many characters, ahead of the part of the work the specialist is given. It stops a constraint such as a date range or a model from being lost in the retelling."),

            Flag("AskJoobyStickyRouting", AskJoobySettingCategory.RoutingAndContext, "True", AskJoobyOverrideMode.TenantFree,
                "Keep a follow up with the same specialist",
                "When True, a message that reads as a follow up to the last run is kept with the specialist that answered that run instead of being routed afresh. It reads as a follow up when it is short, when it refers back (\"yes, do that\", \"and for the other model?\"), or when it is close in meaning to what that specialist handles. A message that clearly moves to another subject is still routed to the specialist for that subject. Turn it off to route every message on its own."),
            Tenant("AskJoobyStickyMaxMessageCharacters", AskJoobySettingCategory.RoutingAndContext, "60", 10, 400, "characters",
                "Longest message that counts as a short follow up",
                "A message of this many characters or fewer is treated as a follow up and stays with the specialist that answered the last run, unless it clearly belongs to a different subject. Short replies such as \"yes\" or \"go ahead\" carry no subject of their own, so routing them on their own sends them to the wrong place."),
            Fixed("AskJoobyStickyEmbeddingFloor", AskJoobySettingCategory.RoutingAndContext, "0.6", 0.3m, 0.8m, "score",
                "Similarity that keeps a longer message with the last specialist",
                "A message too long to count as short, and that does not refer back to the last run, still stays with the specialist that answered it when its closeness in meaning to that specialist's example questions is at or above this score. It is lower than the score needed to choose a specialist outright, because a follow up on the same subject rarely repeats its wording. Higher values make routing stick less."),
            Tenant("AskJoobyCompactionKeepVerbatimMessages", AskJoobySettingCategory.RoutingAndContext, "6", 2, 40, "messages",
                "Recent messages kept word for word after a summary",
                "When a long conversation is summarised, the most recent this many messages stay in the conversation exactly as written, after the summary, instead of being folded into it. What a short reply such as \"yes, do that\" refers to is then still in front of the model, and not only described in a summary."),
            Flag("AskJoobyStructuredSummary", AskJoobySettingCategory.RoutingAndContext, "True", AskJoobyOverrideMode.TenantFree,
                "Write summaries under fixed headings",
                "When True the summary of an old conversation is written under six headings: the current goal, constraints and instructions from the user, established facts with the identifiers and data pointers they rest on, what was tried and failed, open threads and the next step, and the user's last request word for word. Turn it off to have a single free prose paragraph."),
            Tenant("AskJoobyCompactionTimeoutSeconds", AskJoobySettingCategory.RoutingAndContext, "60", 1, 600, "seconds",
                "Time allowed to summarise a conversation",
                "The longest the model may take to write the summary of an old conversation. If it takes longer, or fails, the conversation is left as it was, the failure is logged, and a Summary failed event is recorded against the run that triggered it, so it shows on the Ask Jooby conversations page instead of being skipped silently. The next run tries again."),

            Tenant("AskJoobyDriftMode", AskJoobySettingCategory.StayingOnTrail, "1", 0, 3, "mode",
                "What happens when a run moves away from the request",
                "0 off, 1 observe, 2 steer, 3 enforce. Observe only records that a run moved away from the request, as events and a Drift badge on the Ask Jooby conversations page, and never changes what the run does. Steer also sends the main agent one reminder of the request and the step it is on, and gives it a short window to get back on track. Enforce additionally ends a run that was reminded and did not get back, answering from the evidence it has with the reason Drift. Move from observe to steer, and from steer to enforce, only once the recorded detections have been checked against runs that really did wander."),
            Tenant("AskJoobyDriftOffPlanSpawns", AskJoobySettingCategory.StayingOnTrail, "1", 1, 10, "specialists",
                "Off plan specialists that count as moving away",
                "How many specialists the main agent may send out that the plan did not name, after the one it is held back from once, before the run counts as having moved away from the plan. A repeat of an earlier task is not counted here. Raise it for tenants whose questions legitimately change shape part way through."),
            Tenant("AskJoobyDriftStallModelCalls", AskJoobySettingCategory.StayingOnTrail, "8", 2, 100, "calls",
                "Model calls with no progress on the plan",
                "When a plan exists, how many model calls may pass with no step changing status and no specialist sent out for a step before the run counts as stalled. Ordinary runs that use a plan change a step every few calls, so a long run without one means the work is going round without reaching the next step."),
            Tenant("AskJoobyDriftNoEvidenceCalls", AskJoobySettingCategory.StayingOnTrail, "6", 2, 100, "calls",
                "Tool calls in a row that bring nothing new",
                "How many tool calls in a row may return nothing new before the run counts as having stopped learning. A call brings nothing new when it fails, when its result is identical to an earlier result in the run, when a documentation search finds only Bites already given, or when the report came from a specialist the plan did not name."),
            Tenant("AskJoobyDriftSteerWindowCalls", AskJoobySettingCategory.StayingOnTrail, "4", 1, 20, "calls",
                "Model calls allowed to recover after a reminder",
                "After a reminder in steer or enforce mode, how many model calls the run has to show it is back on track: a plan step changing status, a specialist sent out for a step, or something new learned. A run that updates its plan with a stated reason is also treated as back on track. In enforce mode a run that has not recovered by the end of the window is ended and answered from the evidence it has."),
            Flag("AskJoobyResumeEnabled", AskJoobySettingCategory.StayingOnTrail, "True", AskJoobyOverrideMode.TenantFree,
                "Let a stopped run be continued",
                "When True a run that ended for any reason other than completing keeps its plan and a short digest of the evidence it had gathered, and the Continue action, or a typed continue, starts the next run from them instead of from nothing. Turn it off to have every message start cold."),
            Tenant("AskJoobyResumeDigestCharacters", AskJoobySettingCategory.StayingOnTrail, "2400", 200, 8000, "characters",
                "Length of the evidence digest kept for continuing",
                "The most characters of evidence digest stored with a run that ended early and handed to the run that continues it. The digest is built by code from the record of the run, not written by the model. Longer keeps more of what was found but is resent on the first model call of the continued run."),
            Flag("AskJoobyHealthEnabled", AskJoobySettingCategory.StayingOnTrail, "True", AskJoobyOverrideMode.TenantFree,
                "Show run health",
                "When True each run is graded On track, Watching or Off track, with an effort grade of Proportionate, Heavy or Extreme, shown beside the chat and on the Ask Jooby conversations page and available to Ask Jooby as a tool. It only informs: it never stops or steers a run, which the drift mode alone decides."),
            Tenant("AskJoobyHealthWatchPercent", AskJoobySettingCategory.StayingOnTrail, "60", 10, 95, "percent",
                "Share of a limit at which a run is Watching",
                "When any run limit, whether model calls, tool calls, searches, specialists, tokens or time, is used up to this percent, the run is graded Watching."),
            Tenant("AskJoobyHealthOffTrackPercent", AskJoobySettingCategory.StayingOnTrail, "90", 20, 100, "percent",
                "Share of a limit at which a run is Off track",
                "When any run limit is used up to this percent, the run is graded Off track and the advice is to answer now with what has been found."),
            Tenant("AskJoobyEffortHeavyRagSearches", AskJoobySettingCategory.StayingOnTrail, "4", 1, 200, "searches",
                "Documentation searches that make a run heavy",
                "How many documentation searches in one run count as heavy effort. By default twice as many count as extreme. A question whose answer is already known needs at most one."),
            Tenant("AskJoobyEffortHeavyToolCalls", AskJoobySettingCategory.StayingOnTrail, "10", 1, 500, "calls",
                "Tool calls that make a run heavy",
                "How many tool calls in one run count as heavy effort. Raise it for tenants whose questions legitimately need long investigations."),
            Tenant("AskJoobyEffortHeavyDelegations", AskJoobySettingCategory.StayingOnTrail, "4", 1, 100, "specialists",
                "Specialists that make a run heavy",
                "How many specialists sent out in one run count as heavy effort. Most questions need none to three."),
            Tenant("AskJoobyEffortHeavyWastedCalls", AskJoobySettingCategory.StayingOnTrail, "4", 1, 100, "calls",
                "Wasted calls that make a run heavy",
                "How many tool calls that repeated an earlier call or brought nothing new count as heavy effort."),
            Tenant("AskJoobyEffortHeavyCallsAfterEvidence", AskJoobySettingCategory.StayingOnTrail, "6", 1, 100, "calls",
                "Calls after enough evidence that make a run heavy",
                "How many calls made after the run already held enough evidence to answer count as heavy effort."),
            Tenant("AskJoobyEffortHeavyTokensPerEvidence", AskJoobySettingCategory.StayingOnTrail, "40000", 1000, 1000000, "tokens",
                "Tokens per piece of evidence that make a run heavy",
                "How many tokens spent for each piece of evidence found count as heavy effort. A piece of evidence is a tool result that brought something new."),
            Tenant("AskJoobyEffortHeavySpawnsOverPlan", AskJoobySettingCategory.StayingOnTrail, "2", 1, 50, "specialists",
                "Specialists beyond the plan that make a run heavy",
                "How many more specialists than the plan has steps for count as heavy effort. It applies only when the run wrote a plan."),
            TenantReal("AskJoobyEffortExtremeMultiplier", AskJoobySettingCategory.StayingOnTrail, "2.0", 1.1m, 10, "times",
                "Multiple of a heavy threshold that makes a run extreme",
                "A run is graded Extreme when any effort measure reaches this multiple of its heavy threshold, or when three measures are heavy at once."),
            Tenant("AskJoobyEvidenceSufficientItems", AskJoobySettingCategory.StayingOnTrail, "8", 1, 50, "items",
                "Evidence items that are enough to answer",
                "How many pieces of new evidence a run needs before any further calls are counted as made after there was enough evidence."),

            Tenant("AskJoobyRagTopK", AskJoobySettingCategory.Retrieval, "3", 1, 20, "documents",
                "Documents returned by a documentation search",
                "How many documentation passages come back from one search. More passages give the model more to ground on but also more to be distracted by, and each is resent on every later model call. Three to five suits most agents."),
            TenantReal("AskJoobyRagMinScore", AskJoobySettingCategory.Retrieval, "0.013", 0, 1, "score",
                "Smallest fused search score kept",
                "Passages scoring below this after keyword and vector results are fused are dropped. Fused scores are small, so values in the hundredths are normal. Raise it if irrelevant passages keep appearing; lower it if searches return nothing useful."),
            Tenant("AskJoobyRagCandidateCount", AskJoobySettingCategory.Retrieval, "40", 1, 200, "candidates",
                "Candidates considered before ranking",
                "How many passages the search gathers before the reranker picks the best few. A wider pool finds more but costs more reranking."),
            Tenant("AskJoobyRagMaxCandidateCharacters", AskJoobySettingCategory.Retrieval, "3500", 200, 20000, "characters",
                "Longest candidate passage passed to the reranker",
                "Candidates longer than this are truncated before reranking. It bounds the reranking cost; very long passages are rarely the most relevant."),
            Tenant("AskJoobyRagPromotionBudgetCharacters", AskJoobySettingCategory.Retrieval, "6000", 500, 50000, "characters",
                "Text promoted in full from a search",
                "The total characters of the best passages that are returned in full rather than as a pointer. It bounds how much each search adds to the context."),
            TenantReal("AskJoobyRerankerMinScore", AskJoobySettingCategory.Retrieval, "-100", -1000, 1000, "score",
                "Smallest reranker score kept",
                "Passages the reranker scores below this are dropped. The default of -100 drops nothing, which means a search always returns its top passages even when none is relevant. Calibrate against real questions before raising it. A reranker that scores as a probability, such as the Qwen rerankers, scores 0 to 1, while the BGE rerankers score logits that can be negative, so recalibrate before setting this."),
            OptionalReal("AskJoobyRelevanceFloor", AskJoobySettingCategory.Retrieval, -1000, 1000, "score",
                "Smallest relevance score a returned passage may have",
                "Left unset, a documentation search always returns its best passages even when none of them answers the question. When set, a passage the reranker scores below this is left out, and a search where every passage falls below it says that nothing sufficiently relevant was found instead of returning noise. The reranker's scale is its own and is not comparable with the fused search score, so do not guess a value: run the golden questions, read the relevance scores shown under each passage, and set it between the scores of passages that answered and passages that did not. It has no effect while reranking is off. A reranker that scores as a probability, such as the Qwen rerankers, scores 0 to 1, while the BGE rerankers score logits that can be negative, so recalibrate before setting this."),
            Limit("AskJoobyMaxSearchesPerTurn", "16", 1, 500, "searches",
                "Documentation searches allowed per run",
                "How many documentation searches one run may make. A run that exhausts it has been searching rather than answering."),
            Limit("AskJoobyMaxToolResultCharacters", "6000", 500, 100000, "characters",
                "Longest tool result shown to the model",
                "Tool results longer than this are truncated before the model sees them, with a note. Each result is resent on every later call, so this is the main lever on how large the context grows during a run."),
            Flag("AskJoobyEnableReranking", AskJoobySettingCategory.Retrieval, "True", AskJoobyOverrideMode.LandlordOnly,
                "Rerank documentation results",
                "When True a reranking model reorders the fused search results. Turning it off is cheaper but noticeably less precise."),
            Flag("AskJoobyEmbedAllMessages", AskJoobySettingCategory.Retrieval, "True", AskJoobyOverrideMode.LandlordOnly,
                "Embed every message for later search",
                "When True each message is embedded so past conversations can be searched by meaning. Turning it off saves embedding calls but removes semantic history search."),
            TenantReal("AskJoobyMemoryDecayHalfLifeDays", AskJoobySettingCategory.Retrieval, "30", 1, 3650, "days",
                "Half life of remembered facts",
                "How quickly a remembered fact loses weight in recall. After this many days a memory counts for half as much. Shorten it for fast moving facts, lengthen it for stable ones."),

            Flag("AskJoobyEnableValidation", AskJoobySettingCategory.Validation, "True", AskJoobyOverrideMode.LandlordOnly,
                "Check answers against the evidence",
                "When True a second model pass checks each draft answer against the documentation and tool results it was based on, and a failed check triggers one revision. It is the main defence against invented detail and adds a model call."),
            Fixed("AskJoobyValidationRagMinScore", AskJoobySettingCategory.Validation, "0.02", 0, 1, "score",
                "Smallest search score used when checking an answer",
                "The retrieval floor applied while validating. Higher than the working floor so that only solid evidence can support or contradict a claim."),
            Flag("AskJoobyValidationEnableThinking", AskJoobySettingCategory.Validation, "False", AskJoobyOverrideMode.LandlordOnly,
                "Let the validator think before judging",
                "When True the validation call uses the model's reasoning mode. It is slower and dearer and rarely changes the verdict."),
            Fixed("AskJoobyValidationThinkingEffort", AskJoobySettingCategory.Validation, "0", 0, 3, "level",
                "Reasoning effort of the validator",
                "0 to 3, used only when validator thinking is on. Higher is slower and more thorough."),
            Fixed("AskJoobyValidationTemperature", AskJoobySettingCategory.Validation, "0.0", 0, 2, "temperature",
                "Sampling temperature of the validator",
                "Keep at 0 so the validator gives the same verdict on the same evidence."),
            Flag("AskJoobyOnTaskCheck", AskJoobySettingCategory.Validation, "True", AskJoobyOverrideMode.TenantFree,
                "Check that the answer addresses the request",
                "When True the validation pass also judges, in the same call, whether the answer addresses what was asked: yes, partly or no. A partly or not at all verdict adds a note to the answer, lists the plan steps the answer left unaddressed when a plan exists, and raises an Off ask badge on the Ask Jooby conversations page. It costs no extra model call. It judges relevance only and does not say that anything stated is wrong."),
            Limit("AskJoobyValidationWallClockSeconds", "90", 1, 600, "seconds",
                "Time allowed for the validation pass",
                "The longest the validation pass may run before it is given up on and the draft answer is used as it stands. The same limit bounds each revision pass, which is given a short further allowance to finish its answer once it is reached."),
            Limit("AskJoobyReviseMaxIterations", "8", 1, 40, "calls",
                "Model calls a revision may make",
                "The most model calls the agent that revises a failed answer may make. A revision is not allowed to send out specialists, so this bounds a small piece of work rather than a whole run."),
            Limit("AskJoobyMaxRevisionsPerTurn", "1", 1, 3, "revisions",
                "Revisions allowed for one answer",
                "How many times a failed answer may be sent back for revision and checked again. After the last allowed revision a note is added instead. One is enough for most answers; more adds calls after the answer has already been shown."),
            Flag("AskJoobyEnableSuggestions", AskJoobySettingCategory.Validation, "True", AskJoobyOverrideMode.TenantFree,
                "Offer follow up suggestions",
                "When True a final model call proposes follow up questions under each answer. Turn it off to save that call."),

            Flag("AskJoobyEnableThinking", AskJoobySettingCategory.ModelBehaviour, "False", AskJoobyOverrideMode.LandlordOnly,
                "Use the model's reasoning mode for agents",
                "When True the main agent and specialists use the model's reasoning mode. It can improve planning and costs substantially more time and tokens. Change it as an experiment, one variable at a time."),
            Fixed("AskJoobyThinkingEffort", AskJoobySettingCategory.ModelBehaviour, "1", 0, 3, "level",
                "Reasoning effort of agents",
                "0 to 3, used only when reasoning mode is on."),
            OptionalReal("AskJoobyTemperature", AskJoobySettingCategory.ModelBehaviour, 0, 2, "temperature",
                "Sampling temperature of agents",
                "Left unset the provider's default applies. Lower values make the agents more repeatable; higher values make them more varied and more likely to wander."),
            Flag("AskJoobyThinkingDisableExplicitly", AskJoobySettingCategory.ModelBehaviour, "True", AskJoobyOverrideMode.LandlordOnly,
                "Tell the provider explicitly that reasoning is off",
                "When True and reasoning mode is off, the request carries an explicit instruction to disable it, which some providers need because they think by default."),
            Fixed("AskJoobyThinkingDialect", AskJoobySettingCategory.ModelBehaviour, "4", 1, 6, "id",
                "Reasoning request dialect of the chat model",
                "How the request asks the model to think, or not, because servers differ. Ids: 1 DeepSeek (thinking.type and reasoning_effort), 2 None (nothing is sent), 3 ReasoningEffort (reasoning_effort only, no off switch), 4 OpenRouterReasoning (reasoning.enabled and reasoning.effort), 5 EnableThinkingFlag (enable_thinking), 6 ChatTemplateKwargs (chat_template_kwargs.enable_thinking)."),
            Fixed("AskJoobyValidationThinkingDialect", AskJoobySettingCategory.ModelBehaviour, "0", 0, 6, "id",
                "Reasoning request dialect of the validator",
                "0 means the same dialect as the chat model; otherwise one of the ids listed under the chat model's dialect."),
            Fixed("AskJoobyAiAnalysisThinkingDialect", AskJoobySettingCategory.ModelBehaviour, "0", 0, 6, "id",
                "Reasoning request dialect of the audit analysis",
                "0 means the same dialect as the chat model; otherwise one of the ids listed under the chat model's dialect."),
            Flag("AskJoobyUtilityEnableThinking", AskJoobySettingCategory.ModelBehaviour, "False", AskJoobyOverrideMode.LandlordOnly,
                "Reasoning mode for routing and summaries",
                "When True the small utility calls, routing, titles and summaries, use reasoning mode. Almost never worth the cost."),
            Fixed("AskJoobyUtilityThinkingEffort", AskJoobySettingCategory.ModelBehaviour, "0", 0, 3, "level",
                "Reasoning effort of routing and summaries",
                "0 to 3, used only when utility reasoning is on."),
            Flag("AskJoobyPlanningCallThinking", AskJoobySettingCategory.ModelBehaviour, "False", AskJoobyOverrideMode.LandlordOnly,
                "Let the first call think, to plan",
                "When True the main agent's first model call, the one that writes the plan, uses the model's reasoning mode at the effort set for agents, and every later call does not. It is an experiment to see whether thinking once at the start keeps a run on trail for less than thinking throughout. Off by default."),
            Flag("AskJoobyRecordPromptPrefixHash", AskJoobySettingCategory.ModelBehaviour, "False", AskJoobyOverrideMode.LandlordOnly,
                "Record a fingerprint of each prompt prefix",
                "When True each model call stores a hash of the start of its prompt so prompt cache misses can be investigated. It is diagnostic and can be left off."),
            Flag("AskJoobyShowPromptCacheShare", AskJoobySettingCategory.ModelBehaviour, "True", AskJoobyOverrideMode.TenantFree,
                "Show the cached share of the prompt in the cost banner",
                "When True the cost banner states how much of the input was served from the prompt cache."),
            TenantReal("AskJoobyNarrativeLengthSlippage", AskJoobySettingCategory.ModelBehaviour, "0.2", 0, 1, "ratio",
                "Slippage allowed on the length of a narrative",
                "A case narrative is asked for in under 350 words. This is the share over that length which is still accepted, so 0.2 accepts up to 420 words. A narrative beyond it is sent back once with the reason and, if it is still too long, is not written. At 0 the length asked for is enforced exactly, which costs a second model run for every near miss."),
            Flag("EnableAskJoobyCostBanner", AskJoobySettingCategory.ModelBehaviour, "True", AskJoobyOverrideMode.TenantFree,
                "Show a cost banner under each answer",
                "When True each answer shows its token use and cost."),

            Limit("AskJoobyRateWindowSeconds", "60", 1, 3600, "seconds",
                "Length of the message rate window",
                "The window in which the message limits below are counted."),
            Limit("AskJoobyMaxMessagesPerUserPerWindow", "20", 1, 1000, "messages",
                "Messages a user may send per window",
                "How many messages one user may send within the rate window before being told to slow down."),
            Limit("AskJoobyMaxMessagesPerTenantPerWindow", "120", 1, 10000, "messages",
                "Messages a tenant may send per window",
                "How many messages all users of one tenant together may send within the rate window."),
            Limit("AskJoobyMaxConcurrentTurnsPerUser", "3", 1, 50, "runs",
                "Runs a user may run at once",
                "How many of one user's runs may be running at the same moment."),
            Limit("AskJoobyMaxConcurrentTurnsPerTenant", "20", 1, 500, "runs",
                "Runs a tenant may run at once",
                "How many runs across one tenant may be running at the same moment. It protects the shared model endpoint from a single tenant."),
            Limit("AskJoobyMaxConcurrentToolCalls", "4", 1, 32, "calls",
                "Tool calls running in parallel",
                "How many tool calls one run may run at the same moment."),

            Limit("AskJoobyWebSearchMaxResults", "5", 1, 20, "results",
                "Results returned by a web search",
                "How many web pages a web search returns to the model."),
            Fixed("AskJoobyWebSearchDepth", AskJoobySettingCategory.Tools, "2", 1, 2, "mode",
                "Depth of a web search",
                "1 for a basic search, 2 for an advanced one that reads pages more thoroughly and costs more."),
            Fixed("AskJoobyWebSearchAnswerMode", AskJoobySettingCategory.Tools, "2", 0, 2, "mode",
                "Whether the search provider writes a summary",
                "0 none, 1 a basic summary, 2 an advanced summary."),
            Fixed("AskJoobyWebSearchRawContentMode", AskJoobySettingCategory.Tools, "2", 0, 2, "mode",
                "Whether page text is returned",
                "0 none, 1 plain text, 2 markdown."),
            Limit("AskJoobyOpenCorporatesMaxResults", "5", 1, 50, "results",
                "Results returned by a company search",
                "How many companies a company registry search returns to the model."),
            Flag("EnableAskJoobyR", AskJoobySettingCategory.Tools, "True", AskJoobyOverrideMode.LandlordOnly,
                "Allow agents to run R",
                "When True agents may write and run R analysis scripts, where an R server is configured."),
            Flag("AskJoobyAllowImageAttachments", AskJoobySettingCategory.Tools, "True", AskJoobyOverrideMode.LandlordOnly,
                "Accept images attached to a conversation",
                "When True a person may attach images, and images inside an attached PDF are sent to the model with its text. Image content cannot be screened by the text guard and is sent to the model provider as it is, including its metadata. Turn it off if the model cannot read images or images must not leave."),

            Flag("AskJoobyEnableAiAnalysis", AskJoobySettingCategory.ChatAudit, "True", AskJoobyOverrideMode.EnvironmentOnly,
                "Analyse audited chats with a model",
                "When True the chat audit export includes a model written analysis of the conversation. Read when the service starts.", true),
            Fixed("AskJoobyAiAnalysisTimeoutSeconds", AskJoobySettingCategory.ChatAudit, "60", 5, 600, "seconds",
                "Time allowed for the audit analysis",
                "How long the model written analysis of an audited chat may take."),
            Flag("AskJoobyAiAnalysisEnableThinking", AskJoobySettingCategory.ChatAudit, "False", AskJoobyOverrideMode.LandlordOnly,
                "Reasoning mode for the audit analysis",
                "When True the audit analysis uses reasoning mode."),
            Fixed("AskJoobyAiAnalysisThinkingEffort", AskJoobySettingCategory.ChatAudit, "0", 0, 3, "level",
                "Reasoning effort of the audit analysis",
                "0 to 3, used only when audit analysis reasoning is on."),
            Fixed("AskJoobyAiAnalysisCodeBudgetCharacters", AskJoobySettingCategory.ChatAudit, "16000", 1000, 200000, "characters",
                "Code and data shown to the audit analysis",
                "How many characters of code and tool output the audit analysis may read."),

            Env("EnableAskJooby", AskJoobySettingType.Bool, "False", false,
                "Ask Jooby is switched on",
                "Whether Ask Jooby is available at all. Read when the service starts."),
            Env("AskJoobyReadOnly", AskJoobySettingType.Bool, "False", false,
                "Ask Jooby may only read",
                "When True agents are given no tools that change anything."),
            Env("AskJoobyRequireWriteApproval", AskJoobySettingType.Bool, "True", false,
                "Writes need the user's approval",
                "When True every change an agent proposes waits for the user to approve it in the chat. Leave on."),
            Env("AskJoobyApiEndpoint", AskJoobySettingType.String, "https://openrouter.ai/api/v1", false,
                "Chat model endpoint", "The base address of the chat completion service."),
            Env("AskJoobyApiKey", AskJoobySettingType.String, null, true,
                "Chat model key", "The key for the chat completion service. Never shown."),
            Env("AskJoobyModel", AskJoobySettingType.String, "qwen/qwen3.8-27b", false,
                "Chat model", "The model that powers the main agent and specialists. Change one variable at a time while measuring."),
            Env("AskJoobyEmbeddingModel", AskJoobySettingType.String, "baai/bge-m3", false,
                "Embedding model", "The model that embeds text for search and routing."),
            Env("AskJoobyEmbeddingApiEndpoint", AskJoobySettingType.String, "https://openrouter.ai/api/v1", false,
                "Embedding endpoint", "The base address of the embedding service."),
            Env("AskJoobyEmbeddingApiKey", AskJoobySettingType.String, null, true,
                "Embedding key", "The key for the embedding service. Never shown."),
            Env("AskJoobyRerankerModel", AskJoobySettingType.String, "qwen/qwen3-reranker-0.6b", false,
                "Reranker model", "The model that reorders search results."),
            Env("AskJoobyRerankerApiEndpoint", AskJoobySettingType.String, "https://openrouter.ai/api/v1/rerank", false,
                "Reranker endpoint", "The address the rerank request is posted to, as written."),
            Env("AskJoobyRerankerApiKey", AskJoobySettingType.String, null, true,
                "Reranker key", "The key for the reranking service. Never shown."),
            Env("AskJoobyValidationModel", AskJoobySettingType.String, "qwen/qwen3.8-27b", false,
                "Validation model", "The model that checks answers against the evidence."),
            Env("AskJoobyValidationApiEndpoint", AskJoobySettingType.String, null, false,
                "Validation endpoint", "The base address of the validation service. Unset means the chat endpoint."),
            Env("AskJoobyValidationApiKey", AskJoobySettingType.String, null, true,
                "Validation key", "The key for the validation service. Never shown."),
            Env("AskJoobyAiAnalysisModel", AskJoobySettingType.String, "qwen/qwen3.8-27b", false,
                "Audit analysis model", "The model that writes the audit analysis."),
            Env("AskJoobyAiAnalysisApiEndpoint", AskJoobySettingType.String, null, false,
                "Audit analysis endpoint", "The base address of the audit analysis service. Unset means the chat endpoint."),
            Env("AskJoobyAiAnalysisApiKey", AskJoobySettingType.String, null, true,
                "Audit analysis key", "The key for the audit analysis service. Never shown."),
            Env("AskJoobyChatInputPromptInjectionMainThreshold", AskJoobySettingType.Decimal, "0.97", false,
                "Prompt injection threshold", "The score at or above which a chat message is refused as a prompt injection."),
            Env("AskJoobyEnableChatInputTopicBoundary", AskJoobySettingType.Bool, "True", false,
                "Topic boundary check", "When True chat messages outside Jube's subject matter are refused."),
            Env("AskJoobyWebSearchProvider", AskJoobySettingType.Int, "1", false,
                "Web search provider", "1 is Tavily."),
            Env("AskJoobyWebSearchApiKey", AskJoobySettingType.String, null, true,
                "Web search key", "The key for the web search provider. Never shown."),
            Env("AskJoobyWebSearchApiEndpoint", AskJoobySettingType.String, "https://api.tavily.com/search", false,
                "Web search endpoint", "The address of the web search provider."),
            Env("AskJoobyOpenCorporatesApiKey", AskJoobySettingType.String, null, true,
                "Company registry key", "The key for the company registry service. Never shown."),
            Env("AskJoobyOpenCorporatesApiEndpoint", AskJoobySettingType.String, "https://api.opencorporates.com/v0.4", false,
                "Company registry endpoint", "The address of the company registry service."),
            Env("AskJoobyAutomatedDailyBudgetMeasure", AskJoobySettingType.String, "Tokens", false,
                "Measure of the automated daily budget",
                "Tokens or Cost. Tokens holds automated runs to AskJoobyAutomatedDailyTokenBudget. Cost holds them to AskJoobyAutomatedDailyCostBudget, falling back to the token budget where no cost has been recorded."),
            Env("AskJoobyRunRetentionDays", AskJoobySettingType.Int, "365", false,
                "Run record retention", "Subject to EnableInfrastructureHealthMetricsPurge being True, the number of days of Ask Jooby run records kept, with their routing decisions and guard rejections, where the conversation is not evidence of a case. 365 by default; 0 keeps them for ever. Runs of a conversation that a case narrative or triage recommendation recorded follow AskJoobyEvidentialRunRetentionDays instead."),
            Env("AskJoobyEvidentialRunRetentionDays", AskJoobySettingType.Int, "2190", false,
                "Evidential run retention", "Subject to EnableInfrastructureHealthMetricsPurge being True, the number of days of Ask Jooby run records kept, with their routing decisions and guard rejections, where the conversation is evidence of a case because a case narrative or triage recommendation recorded it. 2190, six years, by default; 0 keeps them for ever. Never removed while the case is under legal hold. Set to the period the jurisdiction requires."),
            Env("AskJoobyConversationRetentionDays", AskJoobySettingType.Int, "2190", false,
                "Conversation message retention", "Subject to EnableInfrastructureHealthMetricsPurge being True, the number of days of Ask Jooby conversation messages kept. 2190, six years, by default; 0 keeps them for ever. Messages of a conversation tied to a case under legal hold are never removed. Only messages are removed; the conversation rows remain.")
        ];

        private static readonly Dictionary<string, AskJoobySettingDefinition> byKey =
            All.ToDictionary(d => d.Key, StringComparer.Ordinal);

        public static bool TryGet(string? key, out AskJoobySettingDefinition definition)
        {
            if (key is not null && byKey.TryGetValue(key, out var found))
            {
                definition = found;

                return true;
            }

            definition = null!;

            return false;
        }

        public static AskJoobySettingDefinition Get(string key)
        {
            return byKey.TryGetValue(key, out var found)
                ? found
                : throw new ArgumentException($"{key} is not an Ask Jooby setting.", nameof(key));
        }

        private static AskJoobySettingDefinition Limit(string key, string defaultValue, int min, int max, string unit,
            string label, string description)
        {
            var category = key switch
            {
                "AskJoobyMaxSearchesPerTurn" or "AskJoobyMaxToolResultCharacters" => AskJoobySettingCategory.Retrieval,
                "AskJoobyValidationWallClockSeconds" or "AskJoobyReviseMaxIterations"
                    or "AskJoobyMaxRevisionsPerTurn" => AskJoobySettingCategory.Validation,
                "AskJoobyRateWindowSeconds" or "AskJoobyMaxMessagesPerUserPerWindow"
                    or "AskJoobyMaxMessagesPerTenantPerWindow" or "AskJoobyMaxConcurrentTurnsPerUser"
                    or "AskJoobyMaxConcurrentTurnsPerTenant" or "AskJoobyMaxConcurrentToolCalls" =>
                    AskJoobySettingCategory.RateLimits,
                "AskJoobyWebSearchMaxResults" or "AskJoobyOpenCorporatesMaxResults" => AskJoobySettingCategory.Tools,
                _ => AskJoobySettingCategory.TurnLimits
            };

            return new AskJoobySettingDefinition(key, category, AskJoobySettingType.Int, defaultValue, min, max, unit,
                AskJoobyOverrideMode.TenantTighten, false, false, label, description, Introduced);
        }

        private static AskJoobySettingDefinition LimitReal(string key, string defaultValue, decimal min, decimal max,
            string unit, string label, string description)
        {
            return new AskJoobySettingDefinition(key, AskJoobySettingCategory.TurnLimits, AskJoobySettingType.Decimal,
                defaultValue, min, max, unit, AskJoobyOverrideMode.TenantTighten, false, false, label, description,
                Introduced);
        }

        private static AskJoobySettingDefinition Fixed(string key, AskJoobySettingCategory category,
            string defaultValue, decimal min, decimal max, string unit, string label, string description)
        {
            var type = defaultValue.Contains('.') ? AskJoobySettingType.Decimal : AskJoobySettingType.Int;

            return new AskJoobySettingDefinition(key, category, type, defaultValue, min, max, unit,
                AskJoobyOverrideMode.LandlordOnly, false, false, label, description, Introduced);
        }

        private static AskJoobySettingDefinition Tenant(string key, AskJoobySettingCategory category,
            string defaultValue, int min, int max, string unit, string label, string description)
        {
            return new AskJoobySettingDefinition(key, category, AskJoobySettingType.Int, defaultValue, min, max, unit,
                AskJoobyOverrideMode.TenantFree, false, false, label, description, Introduced);
        }

        private static AskJoobySettingDefinition TenantReal(string key, AskJoobySettingCategory category,
            string defaultValue, decimal min, decimal max, string unit, string label, string description)
        {
            return new AskJoobySettingDefinition(key, category, AskJoobySettingType.Decimal, defaultValue, min, max,
                unit, AskJoobyOverrideMode.TenantFree, false, false, label, description, Introduced);
        }

        private static AskJoobySettingDefinition OptionalReal(string key, AskJoobySettingCategory category,
            decimal min, decimal max, string unit, string label, string description)
        {
            return new AskJoobySettingDefinition(key, category, AskJoobySettingType.Decimal, null, min, max, unit,
                AskJoobyOverrideMode.LandlordOnly, false, false, label, description, Introduced);
        }

        private static AskJoobySettingDefinition Flag(string key, AskJoobySettingCategory category,
            string defaultValue, AskJoobyOverrideMode mode, string label, string description,
            bool restartRequired = false)
        {
            return new AskJoobySettingDefinition(key, category, AskJoobySettingType.Bool, defaultValue, null, null,
                string.Empty, mode, restartRequired, false, label, description, Introduced);
        }

        private static AskJoobySettingDefinition Env(string key, AskJoobySettingType type, string? defaultValue,
            bool secret, string label, string description)
        {
            return new AskJoobySettingDefinition(key, AskJoobySettingCategory.Infrastructure, type, defaultValue,
                null, null, string.Empty, AskJoobyOverrideMode.EnvironmentOnly, true, secret, label, description,
                Introduced);
        }
    }
}
