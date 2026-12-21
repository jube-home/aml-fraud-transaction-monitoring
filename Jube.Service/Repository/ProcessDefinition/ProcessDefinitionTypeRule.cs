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

using Jube.Dto.Options;
using Jube.Dto.Repository.ProcessDefinition;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Resources;
using Jube.Service.Repository.ProcessDefinition.Models;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.ProcessDefinition
{
    internal static class ProcessDefinitionTypeRule
    {
        public static ProcessDefinitionTyping Decide(ProcessDefinitionKind kind, bool isNew, int? stored,
            int? requested)
        {
            if (kind != ProcessDefinitionKind.Bpmn)
            {
                return new ProcessDefinitionTyping(null);
            }

            if (requested is { } value && !ProcessTypeRules.IsDeclared(value))
            {
                return new ProcessDefinitionTyping(stored, ProcessDefinitionResources.ProcessTypeInvalid);
            }

            if (isNew)
            {
                return requested is null
                    ? new ProcessDefinitionTyping(null, ProcessDefinitionResources.ProcessTypeRequired)
                    : new ProcessDefinitionTyping(requested);
            }

            if (stored is not null && requested is not null && requested != stored)
            {
                return new ProcessDefinitionTyping(stored, ProcessDefinitionResources.ProcessTypeFixed);
            }

            return new ProcessDefinitionTyping(stored ?? requested);
        }

        public static List<ProcessDefinitionGuardFindingDto> Findings(int? processTypeId, IEnumerable<string> topics,
            string content, IStringLocalizer strings)
        {
            if (processTypeId is not { } type)
            {
                return [];
            }

            var name = strings[$"ProcessTypeName{(ProcessType)type}"].Value;

            var findings = ProcessTypeRules.RefusedTopics(type, topics).Select(topic =>
                new ProcessDefinitionGuardFindingDto
                {
                    Code = ProcessDefinitionResources.ProcessTypeStepNotAllowed,
                    Message = string.Format(strings[ProcessDefinitionResources.ProcessTypeStepNotAllowed], topic, name)
                }).ToList();

            if (!ProcessTypeRules.AllowsCaseForms(type) && ProcessTypeRules.UsesCaseForms(content))
            {
                findings.Add(new ProcessDefinitionGuardFindingDto
                {
                    Code = ProcessDefinitionResources.ProcessTypeFormNotAllowed,
                    Message = string.Format(strings[ProcessDefinitionResources.ProcessTypeFormNotAllowed], name)
                });
            }

            return findings;
        }
    }
}