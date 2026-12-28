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

using System.Linq;
using Jube.Dto.Options;
using Jube.Data.Poco;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Replay;

namespace Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ActivationRules
{
    using EntityAnalysisModelActivationRule =
        EntityAnalysisModelManager.EntityAnalysisModel.Models.Models.EntityAnalysisModelActivationRule;

    public static class KeepArchivedActivationExtensions
    {
        extension(Context context)
        {
            // codeql[cs/too-many-ref-parameters]
            public void KeepArchivedActivation(EntityAnalysisModelActivationRule rule,
                ref double responseElevationHighWaterMark, ref int activationRuleCount,
                ref int? prevailingActivationRuleId, ref string prevailingActivationRuleName)
            {
                var payload = context.EntityAnalysisModelInstanceEntryPayload;
                var archived = payload.ArchivedTransaction;

                if (archived == null)
                {
                    return;
                }

                if (archived.ShadowActivation.TryGetValue(rule.Name, out var shadow))
                {
                    payload.ShadowActivation ??= [];
                    payload.ShadowActivation.TryAdd(rule.Name,
                        new EntityModelActivationRulePayload { Visible = shadow.Visible, Forced = shadow.Forced });

                    context.TraceLog(
                        $"activation rule {rule.Id} is not flagged for reprocessing and keeps its archived shadow activation.");

                    return;
                }

                if (!archived.Activation.TryGetValue(rule.Name, out var entry))
                {
                    context.TraceLog(
                        $"activation rule {rule.Id} is not flagged for reprocessing and has no archived outcome, so it is not evaluated and stays absent.");

                    return;
                }

                if (payload.Activation.ContainsKey(rule.Name))
                {
                    return;
                }

                payload.Activation.Add(rule.Name,
                    new EntityModelActivationRulePayload { Visible = entry.Visible, Forced = entry.Forced });

                context.TraceLog(
                    $"activation rule {rule.Id} is not flagged for reprocessing and keeps its archived activation.");

                if (rule.ReportTable)
                {
                    payload.ArchiveKeys.Add(ActivationKey(context, rule.Name));
                }

                if (entry.Visible)
                {
                    activationRuleCount += 1;
                    prevailingActivationRuleId = rule.Id;
                    prevailingActivationRuleName = rule.Name;
                }

                var contribution = ReplayKeptActivation.Contribution(archived.ResponseElevation.Value, true,
                    rule.LastChangedDate, archived.ArchivedDate, rule.EnableResponseElevation, rule.ResponseElevation);

                switch (contribution)
                {
                    case ReplayKeptContribution.Rule:
                        context.ProcessResponseElevation(rule, ref responseElevationHighWaterMark, false);

                        context.TraceLog(
                            $"activation rule {rule.Id} is unchanged since it was archived, so its own response elevation of {rule.ResponseElevation} is carried into the recomputed response elevation.");

                        break;
                    case ReplayKeptContribution.ArchivedFloor:
                        context.ApplyArchivedResponseElevation(ref responseElevationHighWaterMark);

                        context.TraceLog(
                            $"activation rule {rule.Id} has changed since it was archived, so what it contributed cannot be known and the archived response elevation of {archived.ResponseElevation.Value} is kept as a floor.");

                        break;
                    case ReplayKeptContribution.None:
                    default:
                        break;
                }
            }

            // codeql[cs/too-many-ref-parameters]
            public void KeepArchivedActivationsOfRulesNoLongerActive(ref double responseElevationHighWaterMark,
                ref int activationRuleCount,
                ref int? prevailingActivationRuleId, ref string prevailingActivationRuleName)
            {
                var payload = context.EntityAnalysisModelInstanceEntryPayload;
                var archived = payload.ArchivedTransaction;

                if (archived == null)
                {
                    return;
                }

                var current = context.Snapshot.ModelActivationRules.Select(r => r.Name).ToHashSet();
                var currentIds = context.Snapshot.ModelActivationRules.Select(r => r.Id).ToHashSet();
                var prevailingGone = archived.PrevailingActivationRuleId.HasValue &&
                                     !currentIds.Contains(archived.PrevailingActivationRuleId.Value);
                var keptOrphan = false;

                foreach (var (name, entry) in archived.Activation)
                {
                    if (current.Contains(name) || payload.Activation.ContainsKey(name))
                    {
                        continue;
                    }

                    payload.Activation.Add(name,
                        new EntityModelActivationRulePayload { Visible = entry.Visible, Forced = entry.Forced });

                    keptOrphan = true;

                    context.TraceLog(
                        $"activation {name} belongs to a rule that is deleted or no longer active, so its archived activation is kept.");

                    if (!entry.Visible)
                    {
                        continue;
                    }

                    activationRuleCount += 1;

                    if (!prevailingGone || (archived.PrevailingActivationRuleName != name &&
                                            !string.IsNullOrEmpty(archived.PrevailingActivationRuleName)))
                    {
                        continue;
                    }

                    prevailingActivationRuleId = archived.PrevailingActivationRuleId;
                    prevailingActivationRuleName = name;
                }

                foreach (var (name, entry) in archived.ShadowActivation)
                {
                    if (current.Contains(name))
                    {
                        continue;
                    }

                    payload.ShadowActivation ??= [];
                    payload.ShadowActivation.TryAdd(name,
                        new EntityModelActivationRulePayload { Visible = entry.Visible, Forced = entry.Forced });
                }

                if (keptOrphan)
                {
                    context.ApplyArchivedResponseElevation(ref responseElevationHighWaterMark);
                }
            }

            public void ApplyArchivedResponseElevation(ref double responseElevationHighWaterMark)
            {
                var archived = context.EntityAnalysisModelInstanceEntryPayload.ArchivedTransaction.ResponseElevation;

                if (archived.Value is not > 0 || responseElevationHighWaterMark > archived.Value)
                {
                    return;
                }

                responseElevationHighWaterMark = archived.Value;

                var elevation = context.EntityAnalysisModelInstanceEntryPayload.ResponseElevation;
                elevation.Value = archived.Value;
                elevation.Content = archived.Content;
                elevation.Redirect = archived.Redirect;
                elevation.ForeColor = archived.ForeColor;
                elevation.BackColor = archived.BackColor;
            }
        }

        private static ArchiveKey ActivationKey(Context context, string name)
        {
            return new ArchiveKey
            {
                ProcessingTypeId = (byte)ArchiveKeyProcessingType.ActivationRule,
                Key = name,
                KeyValueBoolean = 1,
                EntityAnalysisModelInstanceEntryGuid =
                    context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid
            };
        }
    }
}