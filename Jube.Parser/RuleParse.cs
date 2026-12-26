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

namespace Jube.Parser
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using Compiler;
    using Data.Query.Models;
    using log4net;
    using Models;

    public static class RuleParse
    {
        public const int InlineFunction = 1;
        public const int GatewayRule = 2;
        public const int AbstractionRule = 3;
        public const int AbstractionCalculation = 4;
        public const int ActivationRule = 5;
        public const int MaximumRuleTextLength = 65536;
        private const int MaximumNestingDepth = 64;

        public static string ClassName(int ruleParseType)
        {
            return ruleParseType switch
            {
                InlineFunction => "InlineFunction",
                GatewayRule => "GatewayRule",
                AbstractionRule => "GatewayRule",
                AbstractionCalculation => "CalculationRule",
                ActivationRule => "ActivationRule",
                _ => null
            };
        }

        public static string[] DefaultReferences()
        {
            var binaryPath = Path.GetDirectoryName(typeof(RuleParse).Assembly.Location);
            var frameworkPath = Path.GetDirectoryName(typeof(object).Assembly.Location);

            if (binaryPath == null || frameworkPath == null)
            {
                return null;
            }

            return
            [
                Path.Join(frameworkPath, "mscorlib.dll"), Path.Join(frameworkPath, "System.dll"),
                Path.Join(frameworkPath, "Microsoft.VisualBasic.dll"),
                Path.Join(frameworkPath, "System.Xml.dll"), Path.Join(binaryPath, "log4net.dll"),
                Path.Join(binaryPath, "Jube.Dictionary.dll"),
                Path.Join(frameworkPath, "System.Collections.dll"),
                Path.Join(binaryPath, "Jube.HttpAdaptationProtocol.dll"),
                Path.Join(binaryPath, "Jube.GraphRecallProtocol.dll"),
                Path.Join(binaryPath, "Jube.Svirfd.dll"),
                Path.Join(frameworkPath, "System.Linq.dll")
            ];
        }

        public static string[] EngineReferences(int ruleParseType)
        {
            var binaryPath = Path.GetDirectoryName(typeof(RuleParse).Assembly.Location);

            if (binaryPath == null)
            {
                return null;
            }

            var references = new List<string>
            {
                Path.Join(binaryPath, "log4net.dll"), Path.Join(binaryPath, "Jube.Dictionary.dll"),
                Path.Join(binaryPath, "Jube.Svirfd.dll")
            };

            if (ruleParseType != ActivationRule)
            {
                return [.. references];
            }

            references.Add(Path.Join(binaryPath, "Jube.HttpAdaptationProtocol.dll"));
            references.Add(Path.Join(binaryPath, "Jube.GraphRecallProtocol.dll"));

            return [.. references];
        }

        private static string WrapForEngine(Parser parser, ParsedRule parsedRule, int ruleParseType,
            bool tryCatchWrap, bool reprocessing)
        {
            if (ruleParseType == AbstractionCalculation)
            {
                parser.WrapAbstractionCalculation(parsedRule, tryCatchWrap);

                return "CalculationRule";
            }

            var wrapped = ruleParseType switch
            {
                InlineFunction => EngineRuleWrapper.InlineFunction(parsedRule.ParsedRuleText, tryCatchWrap),
                GatewayRule when reprocessing =>
                    EngineRuleWrapper.ReprocessingRule(parsedRule.ParsedRuleText, tryCatchWrap),
                GatewayRule => EngineRuleWrapper.GatewayRule(parsedRule.ParsedRuleText, tryCatchWrap),
                AbstractionRule => EngineRuleWrapper.AbstractionRule(parsedRule.ParsedRuleText, tryCatchWrap,
                    parsedRule.Variables),
                ActivationRule => EngineRuleWrapper.ActivationRule(parsedRule.ParsedRuleText, tryCatchWrap),
                _ => null
            };

            if (wrapped == null)
            {
                return null;
            }

            parsedRule.ParsedRuleText = wrapped.Text;
            parsedRule.LineOffset = wrapped.LineOffset;
            parsedRule.CharOffset = wrapped.CharOffset;

            return wrapped.ClassName;
        }

        public static RuleParseResult Execute(string ruleText, int ruleParseType,
            RuleParseEnvironmentDto environment, ILog log, string[] references,
            bool tryCatchWrap = false, bool? showOnlyCacheForPayload = null, bool engineWrap = false,
            bool reprocessing = false)
        {
            ArgumentNullException.ThrowIfNull(environment);

            if (ruleText is { Length: > MaximumRuleTextLength })
            {
                return new RuleParseResult
                {
                    Message = "Error",
                    ErrorSpans = [TooLong()]
                };
            }

            if (ExceedsNestingDepth(ruleText))
            {
                return new RuleParseResult
                {
                    Message = "Error",
                    ErrorSpans =
                    [
                        new ErrorSpan
                        {
                            Line = 0,
                            Message = "The rule nests expressions too deeply and has been refused."
                        }
                    ]
                };
            }

            var parser = new Parser(log, [.. environment.Tokens])
            {
                EntityAnalysisModelRequestXPaths = environment.RequestXPaths.ToDictionary(k => k.Key,
                    v => new EntityAnalysisModelRequestXPath
                    {
                        DataTypeId = v.Value.DataTypeId,
                        DefaultValue = v.Value.DefaultValue,
                        Cache = v.Value.Cache
                    }),
                EntityAnalysisModelInlineScriptProperties = environment.InlineScriptProperties,
                EntityAnalysisModelAbstractionCalculations = environment.AbstractionCalculations,
                EntityAnalysisModelsAbstractionRule = environment.AbstractionRules,
                EntityAnalysisModelsTtlCounters = environment.TtlCounters,
                EntityAnalysisModelsSanctions = environment.Sanctions,
                EntityAnalysisModelsLists = environment.Lists,
                EntityAnalysisModelsDictionaries = environment.Dictionaries,
                EntityAnalysisModelsHttpAdaptations = environment.HttpAdaptations,
                EntityAnalysisModelsExhaustiveAdaptations = environment.ExhaustiveAdaptations,
                EntityAnalysisModelsAdvancedAnalyticsAdaptations = environment.AdvancedAnalyticsAdaptations,
                EntityAnalysisModelsThresholdBreaches = environment.ThresholdBreaches,
                EntityAnalysisModelsGraph = environment.Graph,
                EntityAnalysisModelsSvirfd = environment.Svirfd,
                EntityAnalysisModelsActivationRules = environment.ActivationRules,
                EntityAnalysisModelsInlineFunctions = environment.InlineFunctions
            };

            var errorSpans = new List<ErrorSpan>();

            var parsedRule = new ParsedRule
            {
                ErrorSpans = errorSpans,
                OriginalRuleText = ruleText
            };

            parsedRule = parser.TranslateFromDotNotation(parsedRule,
                showOnlyCacheForPayload ?? ruleParseType == AbstractionRule);

            var referenceErrors = errorSpans.ToList();

            parsedRule = parser.Parse(parsedRule, ruleParseType == AbstractionRule);

            var contractError = RuleReturnContract.Check(parsedRule.ParsedRuleText);

            if (contractError != null)
            {
                if (contractError.Column.HasValue && contractError.EndColumn.HasValue)
                {
                    parsedRule.Locate(contractError.Line, contractError.Column.Value, contractError.EndColumn.Value,
                        contractError);
                }

                parsedRule.ErrorSpans.Add(contractError);
            }

            var sb = new StringBuilder();

            foreach (var softParseErrorSpan in parsedRule.ErrorSpans)
            {
                sb.AppendLine(softParseErrorSpan.Message);
            }

            var className = ClassName(ruleParseType);

            if (engineWrap)
            {
                className = WrapForEngine(parser, parsedRule, ruleParseType, tryCatchWrap, reprocessing);
            }
            else
            {
                parsedRule = ruleParseType switch
                {
                    InlineFunction => parser.WrapInlineFunction(parsedRule, tryCatchWrap),
                    GatewayRule => parser.WrapGatewayRule(parsedRule, tryCatchWrap),
                    AbstractionRule => parser.WrapAbstractionRule(parsedRule, tryCatchWrap),
                    AbstractionCalculation => parser.WrapAbstractionCalculation(parsedRule, tryCatchWrap),
                    ActivationRule => parser.WrapActivationRule(parsedRule, tryCatchWrap),
                    _ => parsedRule
                };
            }

            byte[] compiledBinary = null;

            if (references != null)
            {
                var compile = new Compile();
                compile.CompileCode(parsedRule.ParsedRuleText, log, references, Compile.Language.Vb, false);

                if (!compile.Success)
                {
                    var softErrors = errorSpans.ToList();
                    var lastLine = Math.Max(parsedRule.LineMaps.Count - 1, 0);
                    var compilerErrors = new List<ErrorSpan>();
                    var outside = new List<ErrorSpan>();

                    foreach (var err in compile.Errors)
                    {
                        var line = err.Location.GetLineSpan().StartLinePosition.Line - parsedRule.LineOffset;

                        var span = new ErrorSpan
                        {
                            Message = err.GetMessage(),
                            Start = err.Location.SourceSpan.Start - parsedRule.CharOffset,
                            Length = err.Location.SourceSpan.Length,
                            Line = line
                        };

                        if (line < 0 || line >= parsedRule.LineMaps.Count)
                        {
                            outside.Add(span);
                            continue;
                        }

                        var position = err.Location.GetLineSpan();

                        if (err.Location.IsInSource)
                        {
                            var translatedStart = position.StartLinePosition.Character;
                            var translatedEnd = position.EndLinePosition.Line == position.StartLinePosition.Line
                                ? position.EndLinePosition.Character
                                : int.MaxValue;

                            parsedRule.Locate(line, translatedStart, translatedEnd, span);
                        }

                        if (!referenceErrors.Any(reference => Covers(reference, span)))
                        {
                            compilerErrors.Add(span);
                        }
                    }

                    if (compilerErrors.Count == 0 && softErrors.Count == 0 && outside.Count > 0)
                    {
                        var clamped = outside[0];
                        clamped.Line = lastLine;
                        compilerErrors.Add(clamped);
                    }

                    if (compilerErrors.Count == 0 && softErrors.Count == 0)
                    {
                        compilerErrors.Add(new ErrorSpan
                        {
                            Line = lastLine,
                            Message = "The rule could not be compiled."
                        });
                    }

                    foreach (var span in compilerErrors)
                    {
                        span.Message = $"Line {span.Line + 1}: {span.Message}";
                        sb.AppendLine(span.Message);
                        errorSpans.Add(span);
                    }

                    return new RuleParseResult
                    {
                        Message = sb.ToString(),
                        ErrorSpans = errorSpans,
                        ParsedRuleText = parsedRule.ParsedRuleText,
                        References = Distinct(parsedRule.References)
                    };
                }

                compiledBinary = compile.CompiledAssemblyBinary;
            }

            if (errorSpans.Count > 0)
            {
                return new RuleParseResult
                {
                    Message = "Error",
                    ErrorSpans = errorSpans,
                    ParsedRuleText = parsedRule.ParsedRuleText,
                    References = Distinct(parsedRule.References)
                };
            }

            return new RuleParseResult
            {
                Compiled = references != null,
                Message = "Compiled",
                ParsedRuleText = parsedRule.ParsedRuleText,
                ClassName = className,
                CompiledBinary = compiledBinary,
                References = Distinct(parsedRule.References),
                UsesCursor = parsedRule.UsesCursor
            };
        }

        public static ErrorSpan TooLong()
        {
            return new ErrorSpan
            {
                Line = 0,
                Message = $"The rule is longer than {MaximumRuleTextLength} characters and has been refused."
            };
        }

        private static bool Covers(ErrorSpan soft, ErrorSpan compiler)
        {
            return soft.Line == compiler.Line && soft.Column.HasValue && soft.EndColumn.HasValue &&
                   compiler.Column.HasValue && compiler.EndColumn.HasValue &&
                   compiler.Column.Value < soft.EndColumn.Value && soft.Column.Value < compiler.EndColumn.Value;
        }

        private static bool ExceedsNestingDepth(string ruleText)
        {
            if (string.IsNullOrEmpty(ruleText))
            {
                return false;
            }

            var parenDepth = 0;
            var unaryRun = 0;
            var i = 0;

            while (i < ruleText.Length)
            {
                var c = ruleText[i];

                switch (c)
                {
                    case '"':
                    {
                        i++;

                        while (i < ruleText.Length)
                        {
                            if (ruleText[i] == '"')
                            {
                                if (i + 1 < ruleText.Length && ruleText[i + 1] == '"')
                                {
                                    i += 2;
                                    continue;
                                }

                                break;
                            }

                            i++;
                        }

                        unaryRun = 0;
                        i++;
                        continue;
                    }
                    case '(':
                    {
                        parenDepth++;

                        if (parenDepth > MaximumNestingDepth)
                        {
                            return true;
                        }

                        i++;
                        continue;
                    }
                    case ')':
                    {
                        if (parenDepth > 0)
                        {
                            parenDepth--;
                        }

                        i++;
                        continue;
                    }
                    case '-':
                    {
                        unaryRun++;

                        if (unaryRun > MaximumNestingDepth)
                        {
                            return true;
                        }

                        i++;
                        continue;
                    }
                }

                if (char.IsWhiteSpace(c))
                {
                    i++;
                    continue;
                }

                if (c is 'N' or 'n' && IsNotKeyword(ruleText, i))
                {
                    unaryRun++;

                    if (unaryRun > MaximumNestingDepth)
                    {
                        return true;
                    }

                    i += 3;
                    continue;
                }

                unaryRun = 0;
                i++;
            }

            return false;
        }

        private static bool IsLetterIgnoringCase(char candidate, char upper)
        {
            return candidate == upper || candidate == char.ToLowerInvariant(upper);
        }

        private static bool IsNotKeyword(string ruleText, int index)
        {
            if (index + 3 > ruleText.Length)
            {
                return false;
            }

            if (!IsLetterIgnoringCase(ruleText[index], 'N')
                || !IsLetterIgnoringCase(ruleText[index + 1], 'O')
                || !IsLetterIgnoringCase(ruleText[index + 2], 'T'))
            {
                return false;
            }

            if (index > 0 && IsIdentifierCharacter(ruleText[index - 1]))
            {
                return false;
            }

            var after = index + 3;

            return after >= ruleText.Length || !IsIdentifierCharacter(ruleText[after]);
        }

        private static bool IsIdentifierCharacter(char c)
        {
            return c == '_' || char.IsLetterOrDigit(c) ||
                   char.GetUnicodeCategory(c) is System.Globalization.UnicodeCategory.NonSpacingMark
                       or System.Globalization.UnicodeCategory.SpacingCombiningMark;
        }

        private static List<RuleReference> Distinct(IEnumerable<RuleReference> references)
        {
            return
            [
                .. references
                    .GroupBy(r => (r.Namespace, r.Name))
                    .Select(g => g.OrderBy(r => r.Line).First())
            ];
        }
    }
}