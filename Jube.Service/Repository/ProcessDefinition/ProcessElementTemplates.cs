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

using Jube.Process.Abstractions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Jube.Service.Repository.ProcessDefinition
{
    public static class ProcessElementTemplates
    {
        private const string Schema =
            "https://unpkg.com/@camunda/element-templates-json-schema/resources/schema.json";

        public static string Build(IEnumerable<(string Key, string Name)> agents)
        {
            var templates = new JArray
            {
                ServiceTemplate("jube.agent", "Jube agent step",
                    "Runs a Jube agent as one bounded step. The agent can read and reason but cannot change " +
                    "anything; changes are made by separate steps in the diagram.",
                    "Agent", agents.Select(a => (ProcessTopicCatalogue.AgentPrefix + a.Key, a.Name))),
                ServiceTemplate("jube.case", "Jube case operation",
                    "Carries out one operation on the case the process belongs to, as the process's run-as user.",
                    "Operation", ProcessTopicCatalogue.CaseOperations
                        .Select(o => (ProcessTopicCatalogue.CasePrefix + o.Key, o.Name))),
                ServiceTemplate("jube.notify", "Jube notification",
                    "Sends a notification through one of Jube's guarded channels.",
                    "Channel", ProcessTopicCatalogue.NotifyChannels
                        .Select(c => (ProcessTopicCatalogue.NotifyPrefix + c.Key, c.Name))),
                ServiceTemplate("jube.decision", "Jube decision",
                    "Ends a decision request: applies the decision the requester asked for, or rejects it. Apply " +
                    "checks the case has not changed and that someone other than the requester approved it.",
                    "Outcome", ProcessTopicCatalogue.DecisionOperations
                        .Select(o => (ProcessTopicCatalogue.DecisionPrefix + o.Key, o.Name))),
                ServiceTemplate("jube.approval", "Jube approval",
                    "Ends the approval of a change to a model: approves it as the people who reviewed it, after " +
                    "checking they are different people with the approval permission and not the maker, or rejects it.",
                    "Outcome", ProcessTopicCatalogue.ApprovalOperations
                        .Select(o => (ProcessTopicCatalogue.ApprovalPrefix + o.Key, o.Name))),
                CaseFormTemplate()
            };

            return templates.ToString(Formatting.Indented);
        }

        private static JObject ServiceTemplate(
            string id, string name, string description, string choiceLabel,
            IEnumerable<(string Value, string Name)> choices)
        {
            return new JObject
            {
                ["$schema"] = Schema,
                ["name"] = name,
                ["id"] = id,
                ["description"] = description,
                ["version"] = 1,
                ["appliesTo"] = new JArray("bpmn:ServiceTask"),
                ["elementType"] = new JObject { ["value"] = "bpmn:ServiceTask" },
                ["properties"] = new JArray
                {
                    new JObject
                    {
                        ["label"] = "Implementation type",
                        ["type"] = "Hidden",
                        ["value"] = "external",
                        ["binding"] = new JObject { ["type"] = "property", ["name"] = "camunda:type" }
                    },
                    new JObject
                    {
                        ["label"] = choiceLabel,
                        ["type"] = "Dropdown",
                        ["choices"] = new JArray(choices.Select(c => new JObject
                        {
                            ["name"] = c.Name, ["value"] = c.Value
                        })),
                        ["binding"] = new JObject { ["type"] = "property", ["name"] = "camunda:topic" }
                    }
                }
            };
        }

        private static JObject CaseFormTemplate()
        {
            return new JObject
            {
                ["$schema"] = Schema,
                ["name"] = "Jube case form task",
                ["id"] = "jube.caseform",
                ["description"] = "A human step that shows one of the case workflow's forms to the members of a role.",
                ["version"] = 1,
                ["appliesTo"] = new JArray("bpmn:UserTask"),
                ["elementType"] = new JObject { ["value"] = "bpmn:UserTask" },
                ["properties"] = new JArray
                {
                    new JObject
                    {
                        ["label"] = "Form id",
                        ["description"] = "The guid of the case workflow form, as jube-case-form:<guid>.",
                        ["type"] = "String",
                        ["constraints"] = new JObject
                        {
                            ["notEmpty"] = true,
                            ["pattern"] = new JObject
                            {
                                ["value"] = "^jube-case-form:[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-" +
                                            "[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$",
                                ["message"] = "Must be jube-case-form: followed by the form's guid."
                            }
                        },
                        ["binding"] = new JObject { ["type"] = "property", ["name"] = "camunda:formKey" }
                    },
                    new JObject
                    {
                        ["label"] = "Roles",
                        ["description"] = "Comma separated role names whose members can complete the task.",
                        ["type"] = "String",
                        ["constraints"] = new JObject { ["notEmpty"] = true },
                        ["binding"] = new JObject { ["type"] = "property", ["name"] = "camunda:candidateGroups" }
                    }
                }
            };
        }
    }
}