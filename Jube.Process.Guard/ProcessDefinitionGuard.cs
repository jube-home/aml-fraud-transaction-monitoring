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

using System.Globalization;
using System.Security.Cryptography;
using System.Xml;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;

namespace Jube.Process.Guard
{
    public sealed class ProcessDefinitionGuard(GuardLimits? limits = null, IProcessToolCatalogue? tools = null)
        : IProcessDefinitionGuard
    {
        public const int CurrentVersion = 3;

        private readonly GuardLimits limits = limits ?? GuardLimits.Default;

        public int Version => CurrentVersion;

        public GuardResult Inspect(ProcessDefinitionSubmission submission)
        {
            var findings = new List<GuardFinding>();

            if (!GuardVocabulary.Name.IsMatch(submission.Name))
            {
                findings.Add(new GuardFinding("NameNotAllowed",
                    "The definition name must start with a letter or digit and use only letters, digits, " +
                    "spaces, dots, underscores and hyphens, up to 100 characters."));
            }

            if (submission.Content.Length == 0)
            {
                findings.Add(new GuardFinding("Empty", "The document is empty."));

                return new GuardResult(null, findings);
            }

            if (submission.Content.Length > limits.MaxBytes)
            {
                findings.Add(new GuardFinding("DocumentTooLarge",
                    $"The document is larger than the {limits.MaxBytes} bytes allowed."));

                return new GuardResult(null, findings);
            }

            var state = new WalkState();

            try
            {
                Walk(submission, findings, state);
            }
            catch (XmlException exception)
            {
                findings.Add(new GuardFinding("Malformed",
                    "The document is not well-formed XML, or it uses a DOCTYPE or an external entity, which " +
                    "are not permitted.", exception.LineNumber, exception.LinePosition));
            }

            Conclude(submission, findings, state);

            var warnings = state.UserTasks
                .Where(t => !t.Documented)
                .Select(t => new GuardFinding("UserTaskNeedsInstruction",
                    $"The user task '{t.Id}'" + (string.IsNullOrWhiteSpace(t.Name) ? string.Empty : $" ({t.Name})")
                    + " does not say what the person must do. Add documentation to it, in plain words, as an order.",
                    t.Line, t.Column, true))
                .ToList();

            warnings.AddRange(DocumentationWarnings(state));

            if (findings.Count > 0 || state.DefinitionKey is null)
            {
                return new GuardResult(null, findings);
            }

            findings.AddRange(warnings);

            var hash = Convert.ToHexString(SHA256.HashData(submission.Content)).ToLowerInvariant();

            return new GuardResult(
                new GuardedDefinition(submission.TenantRegistryId, submission.Kind, submission.Name,
                    state.DefinitionKey, submission.Content, hash, CurrentVersion, state.HistoryTimeToLiveDays,
                    state.Topics.Order(StringComparer.Ordinal).ToList(),
                    state.CalledKeys.Order(StringComparer.Ordinal).ToList(),
                    state.DecisionKeys.Order(StringComparer.Ordinal).ToList()),
                findings);
        }

        private void Walk(ProcessDefinitionSubmission submission, List<GuardFinding> findings, WalkState state)
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = limits.MaxBytes,
                MaxCharactersFromEntities = 0,
                IgnoreWhitespace = true,
                IgnoreComments = true
            };

            using var stream = new MemoryStream(submission.Content, false);
            using var reader = XmlReader.Create(stream, settings);
            var lineInfo = (IXmlLineInfo)reader;

            while (reader.Read())
            {
                switch (reader.NodeType)
                {
                    case XmlNodeType.ProcessingInstruction:
                        findings.Add(Finding("ProcessingInstructionNotAllowed",
                            "Processing instructions are not permitted.", lineInfo));

                        break;
                    case XmlNodeType.Text:
                    case XmlNodeType.CDATA:
                        CheckText(reader.Value, findings, lineInfo, state);

                        if (state.CurrentUserTask is { } owner && state.Frames.Count >= 2
                            && state.Frames[^1].Namespace == GuardVocabulary.BpmnModel
                            && state.Frames[^1].Local == "documentation"
                            && state.Frames[^2].Local == "userTask"
                            && !string.IsNullOrWhiteSpace(reader.Value))
                        {
                            owner.Documented = true;
                        }

                        if (state.Frames.Count >= 2
                            && state.Frames[^1].Namespace == GuardVocabulary.BpmnModel
                            && state.Frames[^1].Local == "documentation"
                            && state.Frames[^2].Element is { } documented
                            && !string.IsNullOrWhiteSpace(reader.Value))
                        {
                            documented.Documented = true;
                        }

                        if (state.Frames.Count >= 4
                            && state.Frames[^1].Local == "inputParameter"
                            && state.Frames[^1].Namespace is GuardVocabulary.Camunda or GuardVocabulary.Fluxnova
                            && state.Frames[^4].Element?.Tool is { Inputs.Count: > 0 } toolStep)
                        {
                            var last = toolStep.Inputs[^1];

                            toolStep.Inputs[^1] = (last.Name, reader.Value);
                        }

                        break;
                    case XmlNodeType.EndElement:
                        if (state.Frames.Count > 0)
                        {
                            state.Frames.RemoveAt(state.Frames.Count - 1);
                        }

                        break;
                    case XmlNodeType.Element:
                        var isEmpty = reader.IsEmptyElement;
                        var ns = reader.NamespaceURI;
                        var local = reader.LocalName;

                        if (!VisitElement(reader, lineInfo, submission.Kind, findings, state))
                        {
                            return;
                        }

                        if (!isEmpty)
                        {
                            state.Frames.Add(new Frame(ns, local, state.PendingAttachedTo, state.PendingElement));
                        }

                        state.PendingAttachedTo = null;
                        state.PendingElement = null;

                        break;
                }
            }
        }

        private bool VisitElement(
            XmlReader reader, IXmlLineInfo lineInfo, ProcessDefinitionKind kind, List<GuardFinding> findings,
            WalkState state)
        {
            state.Elements++;

            if (state.Elements > limits.MaxElements)
            {
                findings.Add(Finding("DocumentTooLarge",
                    $"The document has more than the {limits.MaxElements} elements allowed.", lineInfo));

                return false;
            }

            if (reader.Depth > limits.MaxDepth)
            {
                findings.Add(Finding("DocumentTooDeep",
                    $"The document nests deeper than the {limits.MaxDepth} levels allowed.", lineInfo));

                return false;
            }

            var ns = reader.NamespaceURI;
            var local = reader.LocalName;

            if (!state.RootChecked)
            {
                state.RootChecked = true;

                var rootOk = local == "definitions" && (kind == ProcessDefinitionKind.Bpmn
                    ? ns == GuardVocabulary.BpmnModel
                    : GuardVocabulary.DmnModels.Contains(ns));

                if (!rootOk)
                {
                    findings.Add(Finding("RootNotAllowed",
                        "The root element must be definitions in the BPMN or DMN model namespace.", lineInfo));

                    return false;
                }
            }

            var attributes = ReadAttributes(reader, lineInfo, findings);

            if (state.Elements == 1)
            {
                var namespaceAttribute = kind == ProcessDefinitionKind.Bpmn ? "targetNamespace" : "namespace";

                if (!attributes.TryGetValue(namespaceAttribute, out var declared) || string.IsNullOrWhiteSpace(declared))
                {
                    findings.Add(Finding("NamespaceAttributeRequired",
                        $"The definitions element must carry a {namespaceAttribute} attribute, which the engine " +
                        "needs to read the document.", lineInfo));
                }
            }

            CheckElementName(ns, local, kind, findings, lineInfo);

            if (ns == GuardVocabulary.BpmnModel)
            {
                CheckBpmnElement(local, attributes, findings, lineInfo, state);
            }
            else if (GuardVocabulary.DmnModels.Contains(ns) && local == "decision")
            {
                state.Decisions++;
                state.DefinitionKey ??= attributes.GetValueOrDefault("id");

                CheckHistoryTimeToLive(attributes, findings, lineInfo, state);
            }
            else if (ns is GuardVocabulary.Camunda or GuardVocabulary.Fluxnova)
            {
                CheckExtensionElement(local, attributes, findings, lineInfo, state);
            }

            return true;
        }

        private static void CheckElementName(
            string ns, string local, ProcessDefinitionKind kind, List<GuardFinding> findings, IXmlLineInfo lineInfo)
        {
            if (ns == GuardVocabulary.BpmnModel)
            {
                if (kind != ProcessDefinitionKind.Bpmn || !GuardVocabulary.BpmnElements.Contains(local))
                {
                    findings.Add(Finding("ElementNotAllowed",
                        $"The BPMN element '{local}' is not permitted in a definition.", lineInfo));
                }

                return;
            }

            if (GuardVocabulary.DmnModels.Contains(ns))
            {
                if (kind != ProcessDefinitionKind.Dmn || !GuardVocabulary.DmnElements.Contains(local))
                {
                    findings.Add(Finding("ElementNotAllowed",
                        $"The DMN element '{local}' is not permitted in a definition.", lineInfo));
                }

                return;
            }

            if (ns is GuardVocabulary.Camunda or GuardVocabulary.Fluxnova or GuardVocabulary.CamundaDmn)
            {
                if (!GuardVocabulary.ExtensionElements.Contains(local))
                {
                    findings.Add(Finding("ExtensionElementNotAllowed",
                        $"The extension element '{local}' is not permitted: listeners, scripts, connectors and " +
                        "field injection cannot be deployed.", lineInfo));
                }

                return;
            }

            if (ns is GuardVocabulary.BpmnDi or GuardVocabulary.DiagramCommon or GuardVocabulary.DiagramInterchange
                || GuardVocabulary.DmnDiagramNamespaces.Contains(ns))
            {
                return;
            }

            findings.Add(Finding("UnknownNamespace",
                $"The element '{local}' is in a namespace that is not permitted: {ns}.", lineInfo));
        }

        private static Dictionary<string, string> ReadAttributes(
            XmlReader reader, IXmlLineInfo lineInfo, List<GuardFinding> findings)
        {
            var attributes = new Dictionary<string, string>(StringComparer.Ordinal);

            if (!reader.MoveToFirstAttribute())
            {
                return attributes;
            }

            do
            {
                var ns = reader.NamespaceURI;
                var local = reader.LocalName;
                var value = reader.Value;

                if (ns == GuardVocabulary.XmlNamespaces)
                {
                    continue;
                }

                if (value.Length > 4_096)
                {
                    findings.Add(Finding("AttributeTooLong",
                        $"The attribute '{local}' is longer than 4096 characters.", lineInfo));

                    continue;
                }

                if (ExpressionGrammar.ContainsExpression(value))
                {
                    findings.Add(Finding("ExpressionNotAllowed",
                        $"The attribute '{local}' holds an expression, which is not permitted in an attribute.",
                        lineInfo));
                }

                if (ns.Length == 0)
                {
                    if (GuardVocabulary.DeniedAttributes.Contains(local))
                    {
                        findings.Add(Finding("AttributeNotAllowed",
                            $"The attribute '{local}' is not permitted.", lineInfo));
                    }

                    attributes[local] = value;

                    continue;
                }

                if (ns == GuardVocabulary.XmlSchemaInstance)
                {
                    continue;
                }

                if (ns is GuardVocabulary.Camunda or GuardVocabulary.Fluxnova or GuardVocabulary.CamundaDmn)
                {
                    if (!GuardVocabulary.ExtensionAttributes.Contains(local))
                    {
                        findings.Add(Finding("AttributeNotAllowed",
                            $"The attribute '{local}' is not permitted: classes, delegate expressions, " +
                            "expressions, scripts and resources cannot be referenced.", lineInfo));
                    }

                    attributes["ext:" + local] = value;

                    continue;
                }

                findings.Add(Finding("UnknownNamespace",
                    $"The attribute '{local}' is in a namespace that is not permitted: {ns}.", lineInfo));
            } while (reader.MoveToNextAttribute());

            reader.MoveToElement();

            return attributes;
        }

        private static void CheckDueProperty(
            Dictionary<string, string> attributes, List<GuardFinding> findings, IXmlLineInfo lineInfo,
            WalkState state)
        {
            var name = attributes.GetValueOrDefault("name");

            if (name is not (GuardVocabulary.DueProperty or GuardVocabulary.DueBusinessProperty))
            {
                return;
            }

            var frames = state.Frames;

            var onUserTask = state.CurrentUserTask is not null
                             && frames.Count >= 3
                             && frames[^1].Local == "properties"
                             && frames[^2].Local == "extensionElements"
                             && frames[^3].Local == "userTask"
                             && frames[^3].Namespace == GuardVocabulary.BpmnModel;

            if (!onUserTask)
            {
                if (name == GuardVocabulary.DueBusinessProperty)
                {
                    findings.Add(Finding("DueBusinessNotAllowed",
                        $"The property '{name}' belongs on a user task, which is the only step that has a due time.",
                        lineInfo));
                }

                return;
            }

            var task = state.CurrentUserTask!;

            if (name == GuardVocabulary.DueProperty)
            {
                task.HasDue = true;
            }
            else
            {
                task.HasDueBusiness = true;

                var value = attributes.GetValueOrDefault("value") ?? string.Empty;

                if (!TryDuration(value, out var span) || span <= TimeSpan.Zero
                                                      || span > TimeSpan.FromDays(GuardVocabulary.MaximumDueBusinessDays))
                {
                    findings.Add(Finding("DueBusinessNotAllowed",
                        "The working hours due time must be a positive ISO 8601 duration such as PT8H, of at most " +
                        $"{GuardVocabulary.MaximumDueBusinessDays} days.", lineInfo));
                }
            }

            if (task is { HasDue: true, HasDueBusiness: true })
            {
                findings.Add(Finding("DueBusinessConflict",
                    "A user task can be due after a wall clock time (jube.due) or after working hours " +
                    "(jube.dueBusiness), not both.", lineInfo));
            }
        }

        private static bool TryDuration(string value, out TimeSpan span)
        {
            try
            {
                span = XmlConvert.ToTimeSpan(value);

                return true;
            }
            catch (FormatException)
            {
                span = TimeSpan.Zero;

                return false;
            }
        }

        private static void CheckStartFormProperty(
            Dictionary<string, string> attributes, List<GuardFinding> findings, IXmlLineInfo lineInfo,
            WalkState state)
        {
            var name = attributes.GetValueOrDefault("name");

            if (name is not (GuardVocabulary.StartFormProperty or GuardVocabulary.StartFormVariablesProperty))
            {
                return;
            }

            var value = attributes.GetValueOrDefault("value") ?? string.Empty;
            var frames = state.Frames;

            var atProcessLevel = frames.Count >= 3
                                 && frames[^1].Local == "properties"
                                 && frames[^2].Local == "extensionElements"
                                 && frames[^3].Local == "process"
                                 && frames[^3].Namespace == GuardVocabulary.BpmnModel;

            if (!atProcessLevel)
            {
                findings.Add(Finding("StartFormNotAllowed",
                    $"The property '{name}' belongs on the process itself, not on an element inside it.", lineInfo));

                return;
            }

            if (name == GuardVocabulary.StartFormProperty)
            {
                if (!GuardVocabulary.FormGuid.IsMatch(value))
                {
                    findings.Add(Finding("StartFormNotAllowed",
                        "The start form must be the guid of a case form.", lineInfo));
                }

                return;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var parts = value.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var valid = parts.Length <= GuardVocabulary.MaximumStartFormVariables;

            foreach (var part in parts)
            {
                var equals = part.IndexOf('=');

                if (equals <= 0)
                {
                    valid = false;

                    break;
                }

                var variable = part[..equals].Trim();
                var field = part[(equals + 1)..].Trim();

                if (!GuardVocabulary.StartFormVariable.IsMatch(variable)
                    || variable.StartsWith("jube", StringComparison.OrdinalIgnoreCase)
                    || field.Length is 0 or > GuardVocabulary.MaximumStartFormFieldCharacters
                    || !seen.Add(variable))
                {
                    valid = false;

                    break;
                }
            }

            if (!valid)
            {
                findings.Add(Finding("StartFormVariablesNotAllowed",
                    "Start form variables must be up to 20 entries of variable=Field separated by |, each variable " +
                    "a plain name that does not begin with jube, used once.", lineInfo));
            }
        }

        private static void CheckExtensionElement(
            string local, Dictionary<string, string> attributes, List<GuardFinding> findings, IXmlLineInfo lineInfo,
            WalkState state)
        {
            if (local == "property")
            {
                CheckDueProperty(attributes, findings, lineInfo, state);
                CheckStartFormProperty(attributes, findings, lineInfo, state);

                return;
            }

            if (local is "inputParameter" or "outputParameter")
            {
                var frames = state.Frames;

                var step = frames.Count >= 3 && frames[^3].Local == "serviceTask"
                    ? frames[^3].Element?.Tool
                    : null;

                if (step is not null)
                {
                    var parameterName = attributes.GetValueOrDefault("name") ?? string.Empty;

                    if (local == "inputParameter")
                    {
                        step.Inputs.Add((parameterName, string.Empty));
                    }
                    else
                    {
                        step.Outputs.Add(parameterName);
                    }
                }

                return;
            }

            if (local is not ("in" or "out"))
            {
                return;
            }

            var all = attributes.GetValueOrDefault("variables");
            var source = attributes.GetValueOrDefault("source");
            var target = attributes.GetValueOrDefault("target");

            var valid = attributes.Keys.All(key => key is "variables" or "source" or "target")
                        && (all is null || all == "all")
                        && (source is null || GuardVocabulary.Identifier.IsMatch(source))
                        && (target is null || GuardVocabulary.Identifier.IsMatch(target))
                        && (all == "all" || (source is not null && target is not null));

            if (!valid)
            {
                findings.Add(Finding("VariableMappingNotAllowed",
                    "A call activity mapping must be variables=\"all\" or a source and target that are plain " +
                    "variable names.", lineInfo));
            }
        }

        private void CheckBpmnElement(
            string local, Dictionary<string, string> attributes, List<GuardFinding> findings, IXmlLineInfo lineInfo,
            WalkState state)
        {
            switch (local)
            {
                case "process":
                    state.Processes++;
                    state.DefinitionKey ??= attributes.GetValueOrDefault("id");
                    Track(state, "process", attributes, lineInfo);
                    CheckHistoryTimeToLive(attributes, findings, lineInfo, state);

                    break;
                case "boundaryEvent":
                    state.PendingAttachedTo = attributes.GetValueOrDefault("attachedToRef");
                    Track(state, "boundaryEvent", attributes, lineInfo);

                    break;
                case "startEvent":
                case "intermediateCatchEvent":
                case "intermediateThrowEvent":
                    Track(state, local, attributes, lineInfo);

                    break;
                case "endEvent":
                case "exclusiveGateway":
                case "inclusiveGateway":
                case "eventBasedGateway":
                    Track(state, local, attributes, lineInfo);

                    break;
                case "sequenceFlow":
                    Track(state, "sequenceFlow", attributes, lineInfo);

                    break;
                case "timerEventDefinition":
                    if (state.Frames.Count > 0 && state.Frames[^1].Element is { } timerOwner)
                    {
                        timerOwner.IsTimer = true;
                    }

                    break;
                case "errorEventDefinition":
                    var boundary = state.Frames.LastOrDefault(frame => frame.Local == "boundaryEvent"
                                                                       && frame.Namespace == GuardVocabulary.BpmnModel);

                    if (boundary?.AttachedTo is { } attachedTo)
                    {
                        state.ErrorCatches.Add(attachedTo);
                    }

                    break;
                case "serviceTask":
                    var match = attributes.TryGetValue("ext:topic", out var topic)
                        ? GuardVocabulary.Topic.Match(topic)
                        : null;

                    if (attributes.GetValueOrDefault("ext:type") != "external" || match is not { Success: true })
                    {
                        findings.Add(Finding("ServiceTaskNotAllowed",
                            "A service task must be an external task whose topic is in the jube namespace: " +
                            "jube.agent, jube.step, jube.case, jube.notify, jube.decision, jube.approval or jube.tool followed by a name.", lineInfo));

                        break;
                    }

                    state.Topics.Add(topic!);

                    var stepId = attributes.GetValueOrDefault("id") ?? string.Empty;
                    var stepElement = Track(state, "serviceTask", attributes, lineInfo);

                    if (match.Groups["family"].Value == GuardVocabulary.ToolFamily)
                    {
                        stepElement.Tool = new ToolStepState(stepId,
                            topic![ProcessTopicCatalogue.ToolPrefix.Length..], lineInfo.LineNumber,
                            lineInfo.LinePosition);

                        state.ToolSteps.Add(stepElement.Tool);
                    }

                    if (GuardVocabulary.ErrorHandledTopicFamilies.Contains(match.Groups["family"].Value))
                    {
                        state.ErrorHandledTasks.Add((stepId, topic!));
                    }

                    break;
                case "businessRuleTask":
                    CheckBusinessRuleTask(attributes, findings, lineInfo, state);

                    break;
                case "callActivity":
                    if (!attributes.TryGetValue("calledElement", out var called)
                        || !GuardVocabulary.Key.IsMatch(called)
                        || attributes.GetValueOrDefault("ext:calledElementBinding", "latest") != "latest")
                    {
                        findings.Add(Finding("CalledElementNotAllowed",
                            "A call activity must name another process by a plain key and use the latest " +
                            "version.", lineInfo));

                        break;
                    }

                    state.CalledKeys.Add(called);

                    break;
                case "userTask":
                    state.CurrentUserTask = new UserTaskState(
                        attributes.GetValueOrDefault("id") ?? string.Empty, attributes.GetValueOrDefault("name"),
                        lineInfo.LineNumber, lineInfo.LinePosition);

                    state.UserTasks.Add(state.CurrentUserTask);

                    if (attributes.TryGetValue("ext:formKey", out var formKey)
                        && !GuardVocabulary.FormKey.IsMatch(formKey))
                    {
                        findings.Add(Finding("FormKeyNotAllowed",
                            "A user task form key must be jube-case-form: followed by a form guid.", lineInfo));
                    }

                    if (attributes.TryGetValue("ext:candidateGroups", out var groups)
                        && !GuardVocabulary.CandidateGroups.IsMatch(groups))
                    {
                        findings.Add(Finding("CandidateGroupsNotAllowed",
                            "Candidate groups must be a plain comma separated list of role names.", lineInfo));
                    }

                    break;
            }
        }

        private static void CheckBusinessRuleTask(
            Dictionary<string, string> attributes, List<GuardFinding> findings, IXmlLineInfo lineInfo,
            WalkState state)
        {
            var mapping = attributes.GetValueOrDefault("ext:mapDecisionResult");
            var resultVariable = attributes.GetValueOrDefault("ext:resultVariable");

            var valid = attributes.TryGetValue("ext:decisionRef", out var reference)
                        && GuardVocabulary.Key.IsMatch(reference)
                        && attributes.GetValueOrDefault("ext:decisionRefBinding", "latest") == "latest"
                        && !attributes.ContainsKey("ext:type")
                        && !attributes.ContainsKey("ext:topic")
                        && (mapping is null || GuardVocabulary.DecisionResultMappings.Contains(mapping))
                        && (resultVariable is null || GuardVocabulary.Identifier.IsMatch(resultVariable));

            if (!valid)
            {
                findings.Add(Finding("DecisionTaskNotAllowed",
                    "A decision task must name a decision by a plain key, use the latest version, and map its " +
                    "result to a plain variable name.", lineInfo));

                return;
            }

            state.DecisionKeys.Add(reference!);
        }

        private static void CheckHistoryTimeToLive(
            Dictionary<string, string> attributes, List<GuardFinding> findings, IXmlLineInfo lineInfo,
            WalkState state)
        {
            if (attributes.TryGetValue("ext:historyTimeToLive", out var ttl)
                && int.TryParse(ttl, NumberStyles.None, CultureInfo.InvariantCulture, out var days)
                && days is >= 1 and <= 3650)
            {
                state.HistoryTimeToLiveDays ??= days;

                return;
            }

            findings.Add(Finding("HistoryTimeToLiveRequired",
                "Every process and every decision must declare historyTimeToLive as a whole number of days " +
                "from 1 to 3650, so that its history does not grow without bound.", lineInfo));
        }

        private void CheckText(string text, List<GuardFinding> findings, IXmlLineInfo lineInfo, WalkState state)
        {
            if (text.Length > limits.MaxTextLength)
            {
                findings.Add(Finding("TextTooLong",
                    $"A text node is longer than the {limits.MaxTextLength} characters allowed.", lineInfo));

                return;
            }

            if (!ExpressionGrammar.ContainsExpression(text))
            {
                return;
            }

            var container = state.Frames.Count > 0 ? state.Frames[^1] : null;

            var allowedPosition = container is not null
                                  && ((container.Namespace == GuardVocabulary.BpmnModel
                                       && container.Local == "conditionExpression")
                                      || (container.Namespace is GuardVocabulary.Camunda or GuardVocabulary.Fluxnova
                                          && container.Local is "inputParameter" or "outputParameter"));

            if (!allowedPosition)
            {
                findings.Add(Finding("ExpressionNotAllowed",
                    "An expression is permitted only in a sequence flow condition or an input or output " +
                    "parameter.", lineInfo));

                return;
            }

            if (!ExpressionGrammar.TryValidate(text, out var reason))
            {
                findings.Add(Finding("ExpressionNotAllowed", $"The expression is not permitted: {reason}.", lineInfo));
            }
        }

        private static Tracked Track(
            WalkState state, string kind, Dictionary<string, string> attributes, IXmlLineInfo lineInfo)
        {
            var tracked = new Tracked(kind, attributes.GetValueOrDefault("id") ?? string.Empty,
                attributes.GetValueOrDefault("name"), attributes.GetValueOrDefault("sourceRef"),
                lineInfo.LineNumber, lineInfo.LinePosition);

            state.Tracked.Add(tracked);
            state.PendingElement = tracked;

            return tracked;
        }

        private static IEnumerable<GuardFinding> DocumentationWarnings(WalkState state)
        {
            var gateways = state.Tracked
                .Where(t => t.Kind is "exclusiveGateway" or "inclusiveGateway")
                .Select(t => t.Id).ToHashSet(StringComparer.Ordinal);

            foreach (var element in state.Tracked)
            {
                var label = string.IsNullOrWhiteSpace(element.Name) ? string.Empty : $" ({element.Name})";

                switch (element.Kind)
                {
                    case "process" when !element.Documented:
                        yield return new GuardFinding("ProcessNeedsPurpose",
                            $"The process '{element.Id}'{label} does not say what it is for. Document the process " +
                            "itself with a Purpose: line, and optionally Starts when:, Produces: and Owner: lines, " +
                            "so that the file explains itself wherever it travels.",
                            element.Line, element.Column, true);

                        break;
                    case "serviceTask" when !element.Documented:
                        yield return new GuardFinding("StepNeedsDocumentation",
                            $"The step '{element.Id}'{label} does not say in a plain sentence what Jube does here. " +
                            "Add documentation to it.", element.Line, element.Column, true);

                        break;
                    case "exclusiveGateway" or "inclusiveGateway" or "eventBasedGateway" when !element.Documented:
                        yield return new GuardFinding("GatewayNeedsDocumentation",
                            $"The gateway '{element.Id}'{label} does not say what it decides. Add documentation to it.",
                            element.Line, element.Column, true);

                        break;
                    case "startEvent" or "intermediateCatchEvent" or "boundaryEvent"
                        when element.IsTimer && !element.Documented:
                        yield return new GuardFinding("TimerNeedsDocumentation",
                            $"The timer '{element.Id}'{label} does not say what it waits for. Add documentation to it.",
                            element.Line, element.Column, true);

                        break;
                    case "endEvent" when !element.Documented && string.IsNullOrWhiteSpace(element.Name):
                        yield return new GuardFinding("EndEventNeedsOutcome",
                            $"The end '{element.Id}' does not say what the outcome is. Name it or document it.",
                            element.Line, element.Column, true);

                        break;
                    case "sequenceFlow" when element.SourceRef is not null && gateways.Contains(element.SourceRef)
                                             && string.IsNullOrWhiteSpace(element.Name):
                        yield return new GuardFinding("GatewayFlowNeedsName",
                            $"The arrow '{element.Id}' leaving a gateway does not have a name saying when it is followed.",
                            element.Line, element.Column, true);

                        break;
                }
            }
        }

        private void CheckTools(List<GuardFinding> findings, WalkState state)
        {
            foreach (var step in state.ToolSteps)
            {
                var spec = tools?.Find(step.Tool);

                if (spec is null)
                {
                    findings.Add(new GuardFinding("ToolNotAllowed",
                        $"The step '{step.Id}' names the tool '{step.Tool}', which is not a tool a process may " +
                        "call. Choose one from the tool browser.", step.Line, step.Column));

                    continue;
                }

                var declared = new HashSet<string>(StringComparer.Ordinal);

                foreach (var (name, _) in step.Inputs)
                {
                    if (!declared.Add(name))
                    {
                        findings.Add(new GuardFinding("ToolInputDuplicate",
                            $"The step '{step.Id}' gives '{name}' to {step.Tool} more than once.", step.Line,
                            step.Column));

                        continue;
                    }

                    if (spec.Parameters.All(p => p.Name != name))
                    {
                        findings.Add(new GuardFinding("ToolInputUnknown",
                            $"The step '{step.Id}' gives '{name}' to {step.Tool}, which does not take it. It takes: " +
                            (spec.Parameters.Count == 0
                                ? "nothing"
                                : string.Join(", ", spec.Parameters.Select(p => p.Name))) + ".", step.Line,
                            step.Column));
                    }
                }

                foreach (var parameter in spec.Parameters.Where(p => p.Required && !declared.Contains(p.Name)))
                {
                    findings.Add(new GuardFinding("ToolInputMissing",
                        $"The step '{step.Id}' does not give '{parameter.Name}', which {step.Tool} needs.",
                        step.Line, step.Column));
                }

                if (step.Outputs.Count > 1 || step.Outputs.Any(o => !GuardVocabulary.Identifier.IsMatch(o)))
                {
                    findings.Add(new GuardFinding("ToolOutputNotAllowed",
                        $"The step '{step.Id}' may save its result under one plain variable name.", step.Line,
                        step.Column));
                }
            }
        }

        private void Conclude(
            ProcessDefinitionSubmission submission, List<GuardFinding> findings, WalkState state)
        {
            if (!state.RootChecked)
            {
                return;
            }

            if (submission.Kind == ProcessDefinitionKind.Bpmn && state.Processes != 1)
            {
                findings.Add(new GuardFinding("OneProcessPerDefinition",
                    "A BPMN definition must contain exactly one process."));
            }

            if (submission.Kind == ProcessDefinitionKind.Dmn && state.Decisions < 1)
            {
                findings.Add(new GuardFinding("DecisionRequired",
                    "A DMN definition must contain at least one decision."));
            }

            if (state.DefinitionKey is not null && !GuardVocabulary.Key.IsMatch(state.DefinitionKey))
            {
                findings.Add(new GuardFinding("KeyNotAllowed",
                    "The process or decision id must start with a letter and use only letters, digits, " +
                    "underscores and hyphens, up to 64 characters."));
            }

            CheckTools(findings, state);

            foreach (var (id, topic) in state.ErrorHandledTasks)
            {
                if (!state.ErrorCatches.Contains(id))
                {
                    findings.Add(new GuardFinding("ErrorBoundaryRequired",
                        $"The service task '{id}' ({topic}) can raise a modelled error, and an error the diagram " +
                        "does not catch ends the process silently. Attach an error boundary event to it."));
                }
            }
        }

        private static GuardFinding Finding(string code, string message, IXmlLineInfo lineInfo)
        {
            return new GuardFinding(code, message, lineInfo.LineNumber, lineInfo.LinePosition);
        }

        private sealed class UserTaskState(string id, string? name, int line, int column)
        {
            public string Id { get; } = id;
            public string? Name { get; } = name;
            public int Line { get; } = line;
            public int Column { get; } = column;
            public bool Documented { get; set; }
            public bool HasDue { get; set; }
            public bool HasDueBusiness { get; set; }
        }

        private sealed class ToolStepState(string id, string tool, int line, int column)
        {
            public string Id { get; } = id;
            public string Tool { get; } = tool;
            public int Line { get; } = line;
            public int Column { get; } = column;
            public List<(string Name, string Value)> Inputs { get; } = [];
            public List<string> Outputs { get; } = [];
        }

        private sealed class Tracked(string kind, string id, string? name, string? sourceRef, int line, int column)
        {
            public string Kind { get; } = kind;
            public string Id { get; } = id;
            public string? Name { get; } = name;
            public string? SourceRef { get; } = sourceRef;
            public int Line { get; } = line;
            public int Column { get; } = column;
            public bool Documented { get; set; }
            public bool IsTimer { get; set; }
            public ToolStepState? Tool { get; set; }
        }

        private sealed record Frame(string Namespace, string Local, string? AttachedTo, Tracked? Element);

        private sealed class WalkState
        {
            public bool RootChecked { get; set; }
            public int Elements { get; set; }
            public int Processes { get; set; }
            public int Decisions { get; set; }
            public string? DefinitionKey { get; set; }
            public int? HistoryTimeToLiveDays { get; set; }
            public string? PendingAttachedTo { get; set; }
            public Tracked? PendingElement { get; set; }
            public List<Tracked> Tracked { get; } = [];
            public List<ToolStepState> ToolSteps { get; } = [];
            public UserTaskState? CurrentUserTask { get; set; }
            public List<UserTaskState> UserTasks { get; } = [];
            public List<Frame> Frames { get; } = [];
            public HashSet<string> Topics { get; } = new(StringComparer.Ordinal);
            public HashSet<string> CalledKeys { get; } = new(StringComparer.Ordinal);
            public HashSet<string> DecisionKeys { get; } = new(StringComparer.Ordinal);
            public HashSet<string> ErrorCatches { get; } = new(StringComparer.Ordinal);
            public List<(string Id, string Topic)> ErrorHandledTasks { get; } = [];
        }
    }
}
