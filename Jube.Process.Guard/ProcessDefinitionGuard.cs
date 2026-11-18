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
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;

namespace Jube.Process.Guard
{
    public sealed class ProcessDefinitionGuard(GuardLimits? limits = null) : IProcessDefinitionGuard
    {
        public const int CurrentVersion = 2;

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
                            state.Frames.Add(new Frame(ns, local, state.PendingAttachedTo));
                        }

                        state.PendingAttachedTo = null;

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
                CheckStartFormProperty(attributes, findings, lineInfo, state);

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
                    CheckHistoryTimeToLive(attributes, findings, lineInfo, state);

                    break;
                case "boundaryEvent":
                    state.PendingAttachedTo = attributes.GetValueOrDefault("attachedToRef");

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
                            "jube.agent, jube.step, jube.case, jube.notify, jube.decision or jube.approval followed by a name.", lineInfo));

                        break;
                    }

                    state.Topics.Add(topic!);

                    if (GuardVocabulary.ErrorHandledTopicFamilies.Contains(match.Groups["family"].Value))
                    {
                        state.ErrorHandledTasks.Add((attributes.GetValueOrDefault("id") ?? string.Empty, topic!));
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

        private static void Conclude(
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
        }

        private sealed record Frame(string Namespace, string Local, string? AttachedTo);

        private sealed class WalkState
        {
            public bool RootChecked { get; set; }
            public int Elements { get; set; }
            public int Processes { get; set; }
            public int Decisions { get; set; }
            public string? DefinitionKey { get; set; }
            public int? HistoryTimeToLiveDays { get; set; }
            public string? PendingAttachedTo { get; set; }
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
