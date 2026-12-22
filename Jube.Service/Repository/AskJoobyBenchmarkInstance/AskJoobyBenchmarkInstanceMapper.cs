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

using Jube.Data.Poco;
using Jube.Data.Query.GetAskJoobyBenchmarkSummaryQuery.Models;
using Jube.Dto.Repository.AskJoobyBenchmarkInstance;
using Jube.Service.Query.AskJoobyBenchmark;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.AskJoobyBenchmarkInstance
{
    internal static class AskJoobyBenchmarkInstanceMapper
    {
        private static readonly Lazy<Dictionary<string, GoldenAsk>> corpus =
            new(() => GoldenCorpus.Load().Asks.ToDictionary(k => k.Id, StringComparer.Ordinal));

        internal static bool AskExists(string id)
        {
            return corpus.Value.ContainsKey(id);
        }

        internal static AskJoobyBenchmarkInstanceDto ToDto(Data.Poco.AskJoobyBenchmarkInstance model, Guid profileGuid,
            string? profileName, IStringLocalizer strings)
        {
            return new AskJoobyBenchmarkInstanceDto
            {
                Guid = model.Guid,
                ProfileGuid = profileGuid,
                ProfileName = profileName,
                KindId = model.KindId,
                StatusId = model.StatusId,
                CancelRequested = model.CancelRequested == 1,
                Progress = model.Progress,
                StopCauseId = model.StopCauseId,
                StopCause = AskJoobyBenchmarkText.StopCause(strings, model.StopCauseId),
                ErrorCodeId = model.ErrorCodeId,
                Error = AskJoobyBenchmarkText.Error(strings, model.ErrorCodeId),
                Model = model.Model,
                EndpointHost = model.EndpointHost,
                ThinkingDialectId = model.ThinkingDialectId,
                EnableThinking = model.EnableThinking == 1,
                ThinkingEffort = model.ThinkingEffort,
                PlanningCallThinking = model.PlanningCallThinking == 1,
                Repeats = model.Repeats,
                AreaIds = [.. Split(model.AreaIds).Select(int.Parse)],
                MaxAsks = model.MaxAsks,
                MaxTokens = model.MaxTokens,
                AsksTotal = model.AsksTotal,
                AsksDone = model.AsksDone,
                AsksPassed = model.AsksPassed,
                AsksErrored = model.AsksErrored,
                ProbesTotal = model.ProbesTotal,
                ProbesPassed = model.ProbesPassed,
                ProbesWarned = model.ProbesWarned,
                ProbesFailed = model.ProbesFailed,
                InputTokens = model.InputTokens,
                OutputTokens = model.OutputTokens,
                CorpusHash = model.CorpusHash,
                RagBuild = model.RagBuild,
                SettingsStamp = model.SettingsStamp,
                CreatedUser = model.CreatedUser,
                EgressConfirmedUser = model.EgressConfirmedUser,
                EgressConfirmedDate = Utc(model.EgressConfirmedDate),
                CreatedDate = Utc(model.CreatedDate),
                StartedDate = Utc(model.StartedDate),
                CompletedDate = Utc(model.CompletedDate),
                HeartbeatDate = Utc(model.HeartbeatDate),
                LoadMaxConcurrency = model.LoadMaxConcurrency,
                LoadPromptTokens = model.LoadPromptTokens
            };
        }

        internal static AskJoobyBenchmarkInstanceProbeResultDto ToDto(AskJoobyBenchmarkProbeResult model,
            IStringLocalizer probes)
        {
            return new AskJoobyBenchmarkInstanceProbeResultDto
            {
                ProbeId = model.ProbeId,
                Title = AskJoobyBenchmarkText.ProbeTitle(probes, model.ProbeId),
                Meaning = AskJoobyBenchmarkText.ProbeMeaning(probes, model.ProbeId),
                OutcomeId = model.OutcomeId,
                Blocking = model.Blocking == 1,
                ObservedId = model.ObservedId,
                Observed = AskJoobyBenchmarkText.Observed(probes, model.ProbeId, model.ObservedId),
                ObservedValue = model.ObservedValue,
                HttpStatus = model.HttpStatus,
                Hint = AskJoobyBenchmarkText.ProbeHint(probes, model.ProbeId, model.OutcomeId),
                Sample = model.Sample,
                InputTokens = model.InputTokens,
                OutputTokens = model.OutputTokens,
                DurationMs = model.DurationMs
            };
        }

        internal static AskJoobyBenchmarkInstanceLoadResultDto ToDto(AskJoobyBenchmarkLoadResult model)
        {
            return new AskJoobyBenchmarkInstanceLoadResultDto
            {
                Concurrency = model.Concurrency,
                Requests = model.Requests,
                Errored = model.Errored,
                FirstTokenP50Ms = model.FirstTokenP50Ms,
                FirstTokenP95Ms = model.FirstTokenP95Ms,
                DurationP50Ms = model.DurationP50Ms,
                DurationP95Ms = model.DurationP95Ms,
                OutputTokensPerSecond = model.OutputTokensPerSecond,
                InputTokens = model.InputTokens,
                OutputTokens = model.OutputTokens
            };
        }

        internal static AskJoobyBenchmarkInstanceAskResultDto ToDto(AskJoobyBenchmarkAskResult model,
            IStringLocalizer strings)
        {
            corpus.Value.TryGetValue(model.AskId, out var ask);

            return new AskJoobyBenchmarkInstanceAskResultDto
            {
                AskId = model.AskId,
                Ask = ask?.Ask,
                CapabilityId = model.CapabilityId,
                AreaId = model.AreaId,
                Repeat = model.Repeat,
                Passed = model.Passed == 1,
                ErrorKindId = model.ErrorKindId,
                ErrorKind = AskJoobyBenchmarkText.AskError(strings, model.ErrorKindId),
                StopReason = model.StopReasonId is { } stop
                    ? ((Data.Repository.Models.AskJoobyRunStopReason)stop).ToString()
                    : null,
                ExpectedTools = ask?.ExpectedTools ?? [],
                ExpectedToolsCalled = model.ExpectedToolsCalled,
                ToolCalls = model.ToolCalls,
                FailedToolCalls = model.FailedToolCalls,
                UnexpectedWriteCalls = model.UnexpectedWriteCalls,
                RagSearches = model.RagSearches,
                Delegations = model.Delegations,
                ModelCalls = model.ModelCalls,
                MaxToolCalls = ask?.Budget.MaxToolCalls ?? 0,
                MaxModelCalls = ask?.Budget.MaxModelCalls ?? 0,
                InputTokens = model.InputTokens,
                OutputTokens = model.OutputTokens,
                DurationMs = model.DurationMs,
                RoutedAgentType = model.RoutedAgentType,
                ExpectedRoute = ask?.ExpectedRoute,
                RouteMatched = model.RouteMatched is null ? null : model.RouteMatched == 1,
                Failures =
                [
                    .. Split(model.FailureIds).Select(s => AskJoobyBenchmarkText.Failure(strings,
                        (GoldenFailure)int.Parse(s)))
                ],
                AnswerExcerpt = model.AnswerExcerpt,
                ConversationId = model.AskJoobyConversationId
            };
        }

        internal static AskJoobyBenchmarkInstanceSummaryRowDto ToDto(GetAskJoobyBenchmarkSummaryRowDto row)
        {
            return new AskJoobyBenchmarkInstanceSummaryRowDto
            {
                AreaId = row.AreaId,
                Asks = row.Asks,
                Passed = row.Passed,
                PassRate = row.PassRate,
                ToolRecall = row.ToolRecall,
                WastedCallsPerAsk = row.WastedCallsPerAsk,
                UnexpectedWriteCalls = row.UnexpectedWriteCalls,
                MeanTokensPerAsk = row.MeanTokensPerAsk,
                DurationP50Ms = row.DurationP50Ms,
                DurationP90Ms = row.DurationP90Ms,
                FlakeRate = row.FlakeRate,
                InputTokens = row.InputTokens,
                OutputTokens = row.OutputTokens
            };
        }

        internal static AskJoobyBenchmarkInstanceErrorCountDto ToDto(GetAskJoobyBenchmarkSummaryErrorDto row,
            IStringLocalizer strings)
        {
            return new AskJoobyBenchmarkInstanceErrorCountDto
            {
                ErrorKindId = row.ErrorKindId,
                ErrorKind = AskJoobyBenchmarkText.AskError(strings, row.ErrorKindId),
                Count = row.Count
            };
        }

        internal static AskJoobyBenchmarkInstanceViabilityDto ToDto(BenchmarkViabilityResult result)
        {
            return new AskJoobyBenchmarkInstanceViabilityDto
            {
                Score = result.Score,
                Low = result.Low,
                High = result.High,
                NoBaseline = result.NoBaseline,
                TooFewAsks = result.TooFewAsks,
                GateFailures = [.. result.GateFailures],
                Components =
                [
                    .. result.Components.Select(s => new AskJoobyBenchmarkInstanceViabilityComponentDto
                        { Name = s.Name, Weight = s.Weight, Value = s.Value })
                ],
                Version = result.Version,
                BaselineWeak = result.BaselineWeak,
                Partial = result.Partial
            };
        }

        internal static AskJoobyBenchmarkInstanceRoleVerdictDto ToDto(RoleVerdict verdict)
        {
            return new AskJoobyBenchmarkInstanceRoleVerdictDto
            {
                MainChat = verdict.MainChat, Validator = verdict.Validator, Utility = verdict.Utility,
                JsonSteps = verdict.JsonSteps
            };
        }

        internal static AskJoobyBenchmarkInstanceRecommendationCellDto ToDto(RecommendationCell cell)
        {
            return new AskJoobyBenchmarkInstanceRecommendationCellDto
            {
                RoleId = (int)cell.Role,
                MemoryTierId = cell.MemoryTierId,
                ProfileName = cell.ProfileName,
                NoteId = (int)cell.Note,
                DurationP50Ms = cell.DurationP50Ms
            };
        }

        internal static List<string> Split(string? list)
        {
            return string.IsNullOrWhiteSpace(list)
                ? []
                : [.. list.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
        }

        private static DateTimeOffset? Utc(DateTime? value)
        {
            return value is { } date ? Utc(date) : null;
        }

        private static DateTimeOffset Utc(DateTime value)
        {
            return new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc));
        }
    }
}