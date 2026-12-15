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

using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.Dto.Forms;
using Jube.Dto.Options;
using Jube.Dto.Query.FormModel;
using Jube.Parser;
using Jube.Parser.Dependency.Models;
using Jube.Service.Query.FormModel;
using Jube.Validations.EntityAnalysisModelTag;
using Xunit;

namespace Jube.Test.Service.Query.FormModel
{
    [Trait("Category", "Unit")]
    public sealed class FormModelEditorTests
    {
        private static readonly string[] builderRoles = ["scriptType", "builder", "builderJson", "coder"];

        private static readonly string[] knownFieldEditors =
        [
            "ruleBuilder", "caseFilter", "exhaustiveDataset", "exhaustiveFilter", "datasource", "caseSql",
            "caseTemplate", "aggregationParameters", "outcome"
        ];

        private static readonly FormModelRegistry registry =
            FormModelRegistry.Build(typeof(FormEndpointAttribute).Assembly,
                typeof(EntityAnalysisModelTagDtoValidator).Assembly);

        public static IEnumerable<object[]> Areas()
        {
            return registry.Areas.Order().Select(area => new object[] { area });
        }

        public static IEnumerable<object[]> WithEditors()
        {
            return registry.Areas.Order().Where(area =>
            {
                registry.TryGet(area, out var model);

                return model!.Editors.Count > 0;
            }).Select(area => new object[] { area });
        }

        private static FormModelDto Model(string area)
        {
            registry.TryGet(area, out var model).Should().BeTrue();

            return model!;
        }

        [Fact]
        public void TheDatasourceEditorStandsInForTheSixPropertiesThatMakeUpADatasourceDisplay()
        {
            var model = Model("VisualisationRegistryDatasource");
            var editor = model.Editors.Should().ContainSingle(e => e.Kind == "datasource").Subject;

            editor.Roles.Should().BeEquivalentTo(new Dictionary<string, string>
            {
                ["command"] = "command",
                ["displayKind"] = "displayKindId",
                ["grid"] = "includeGrid",
                ["template"] = "templateText",
                ["mapping"] = "mapping",
                ["gridHidden"] = "gridHidden"
            });
            model.Fields.Where(field => field.Editor == "datasource").Select(field => field.Name)
                .Should().BeEquivalentTo("command", "includeGrid", "displayKindId", "templateText", "mapping",
                    "gridHidden");
            model.Fields.Single(field => field.Name == "mapping").Type.Should().Be("json");
        }

        [Fact]
        public void TheLegacyKendoDisplayPropertiesAreNoLongerFormFields()
        {
            var names = Model("VisualisationRegistryDatasource").Fields.Select(field => field.Name).ToList();

            names.Should().NotContain(["includeDisplay", "visualisationText", "visualisationTypeId"]);
        }

        [Fact]
        public void EveryRuleParseTypeEqualsTheParserConstantOfTheSameName()
        {
            foreach (var member in Enum.GetValues<RuleParseType>())
            {
                typeof(RuleParse).GetField(member.ToString())!.GetRawConstantValue().Should().Be((int)member,
                    member.ToString());
            }
        }

        [Fact]
        public void TheRuleEditorsReachTheModelWithTheirParseTypeAndRoles()
        {
            var gateway = Model("EntityAnalysisModelGatewayRule").Editors.Single();

            gateway.Kind.Should().Be("ruleBuilder");
            gateway.ParseType.Should().Be((int)RuleParseType.GatewayRule);
            gateway.Roles.Should().Equal(new Dictionary<string, string>
            {
                ["scriptType"] = "ruleScriptTypeId",
                ["builder"] = "builderRuleScript",
                ["builderJson"] = "json",
                ["coder"] = "coderRuleScript"
            });

            Model("EntityAnalysisModelReprocessingRule").Editors.Single().ParseType.Should()
                .Be((int)RuleParseType.GatewayRule);
            Model("EntityAnalysisModelActivationRule").Editors.Single(editor => editor.Kind == "ruleBuilder").ParseType
                .Should()
                .Be((int)RuleParseType.ActivationRule);
            Model("EntityAnalysisModelAbstractionRule").Editors.Single(editor => editor.Kind == "ruleBuilder").ParseType
                .Should()
                .Be((int)RuleParseType.AbstractionRule);
        }

        [Fact]
        public void TheRuleToolsEditorSitsOnTheActivationRuleAndClaimsNoField()
        {
            var model = Model("EntityAnalysisModelActivationRule");
            var tools = model.Editors.Should().ContainSingle(editor => editor.Kind == "ruleTools").Subject;

            tools.ParseType.Should().Be((int)RuleToolsType.ActivationRule);
            tools.Roles.Should().BeEmpty();
            tools.Reads.Should().BeEmpty();
            model.Editors.Should().ContainSingle(editor => editor.Kind == "ruleBuilder");
        }

        [Fact]
        public void OnlyTheActivationRuleCarriesTheRuleToolsEditor()
        {
            registry.Areas.Where(area => Model(area).Editors.Any(editor => editor.Kind == "ruleTools"))
                .Should().Equal("EntityAnalysisModelActivationRule");
        }

        [Fact]
        public void EveryRuleToolsTypeNamesAModelEntityKindTheDependencyServiceUnderstands()
        {
            foreach (var type in Enum.GetValues<RuleToolsType>())
            {
                Enum.TryParse<ModelEntityKind>(type.ToString(), false, out _).Should().BeTrue();
            }
        }

        [Fact]
        public void ACoderOnlyRuleEditorNamesOnlyTheCoderProperty()
        {
            var calculation = Model("EntityAnalysisModelAbstractionCalculation").Editors.Single();
            var function = Model("EntityAnalysisModelInlineFunction").Editors.Single();

            calculation.Roles.Should().Equal(new Dictionary<string, string> { ["coder"] = "functionScript" });
            function.Roles.Should().Equal(new Dictionary<string, string> { ["coder"] = "functionScript" });
            calculation.ParseType.Should().Be((int)RuleParseType.AbstractionCalculation);
            function.ParseType.Should().Be((int)RuleParseType.InlineFunction);
        }

        [Fact]
        public void TheCaseFilterEditorClaimsItsSelectAndFilterJson()
        {
            var editor = Model("CaseWorkflowFilter").Editors.Single();

            editor.Kind.Should().Be("caseFilter");
            editor.ParseType.Should().BeNull();
            editor.Roles.Should().Equal(new Dictionary<string, string>
            {
                ["select"] = "selectJson",
                ["filter"] = "filterJson"
            });
        }

        [Fact]
        public void TheExhaustiveDatasetEditorClaimsBothDatasetIdsAndOnlyReadsTheSourceAndStatus()
        {
            var editor = Model("ExhaustiveSearchInstance").Editors
                .Single(candidate => candidate.Kind == "exhaustiveDataset");

            editor.ParseType.Should().BeNull();
            editor.Roles.Should().Equal(new Dictionary<string, string>
            {
                ["csv"] = "exhaustiveInstanceCsvId",
                ["json"] = "exhaustiveInstanceJsonId"
            });
            editor.Reads.Should().Equal(new Dictionary<string, string>
            {
                ["source"] = "dataSourceId",
                ["status"] = "statusId"
            });
        }

        [Fact]
        public void TheExhaustiveFilterEditorClaimsTheFilterRulesAloneAndReadsTheDataSource()
        {
            var editor = Model("ExhaustiveSearchInstance").Editors
                .Single(candidate => candidate.Kind == "exhaustiveFilter");

            editor.Roles.Should().Equal(new Dictionary<string, string> { ["filterJson"] = "filterJson" });
            editor.Reads.Should().Equal(new Dictionary<string, string>
            {
                ["source"] = "dataSourceId",
                ["csv"] = "exhaustiveInstanceCsvId",
                ["json"] = "exhaustiveInstanceJsonId"
            });
        }

        [Fact]
        public void TheExhaustiveFormDrawsNoDerivedOrApiOnlyProperty()
        {
            var model = Model("ExhaustiveSearchInstance");

            model.Fields.Select(field => field.Name).Should()
                .NotContain(["filterSql", "filterTokens", "categoricalOptionsJson", "anomalyReportJson"]);
            model.Groups.Select(group => group.Path).Should().NotContain("Categorical Variables");
            model.Fields.Single(field => field.Name == "filterJson").Label.Should().Be("Filter rules");
        }

        [Fact]
        public void TheCaseWorkflowFilterFormDrawsNoFilterTokensAndKeepsItsFilterEditor()
        {
            var model = Model("CaseWorkflowFilter");

            model.Fields.Select(field => field.Name).Should().NotContain("filterTokens");
            model.Editors.Should().ContainSingle(editor => editor.Kind == "caseFilter");
        }

        [Theory]
        [InlineData("CaseWorkflowAction", "HttpEndpoint")]
        [InlineData("CaseWorkflowMacro", "HttpEndpoint")]
        [InlineData("CaseWorkflowDisplay", "Template")]
        [InlineData("CaseWorkflowForm", "Template")]
        [InlineData("CaseWorkflowStatus", "HttpEndpoint")]
        public void TheCaseSqlCardFollowsIdentityAndLeadsWhatConsumesItsRows(string area, string consumer)
        {
            var paths = Model(area).Groups.Select(group => group.Path).ToList();

            paths[0].Should().Be("Identity");
            paths.IndexOf("Sql").Should().BeLessThan(paths.IndexOf(consumer));
            Model(area).Groups.Single(group => group.Path == "Sql").Label.Should().Be("SQL for the case");
        }

        [Theory]
        [InlineData("CaseWorkflowFormValidator", "sql")]
        [InlineData("CaseWorkflowChecklistItem", "showSql")]
        [InlineData("CaseWorkflowChecklistItem", "validateSql")]
        public void ABooleanSqlMemberIsDrawnAsASqlBoxWithAnExample(string area, string name)
        {
            var field = Model(area).Fields.Single(candidate => candidate.Name == name);

            field.Widget.Should().Be("sql");
            field.Placeholder.Should().StartWith("select ");
        }

        [Theory]
        [InlineData("CaseWorkflowDisplay")]
        [InlineData("CaseWorkflowForm")]
        public void TheCaseTemplateEditorClaimsTheHtmlOfADisplayAndAForm(string area)
        {
            var editor = Model(area).Editors.Single(candidate => candidate.Kind == "caseTemplate");

            editor.Roles.Should().ContainSingle().Which.Should()
                .Be(new KeyValuePair<string, string>("html", "html"));
        }

        [Theory]
        [MemberData(nameof(WithEditors))]
        public void NoFieldAnEditorWritesIsReadOnlyBecauseTheFormWouldNeverSendIt(string area)
        {
            var model = Model(area);
            var written = model.Editors.SelectMany(editor => editor.Roles.Values).ToHashSet();

            model.Fields.Where(field => written.Contains(field.Name) && field.ReadOnly)
                .Select(field => field.Name)
                .Should().BeEmpty($"{area} must send every property its editors write");
        }

        [Fact]
        public void TheDataSourceAndStatusAnEditorReadsStayOrdinaryFormFields()
        {
            var model = Model("ExhaustiveSearchInstance");
            var claimed = model.Editors.SelectMany(editor => editor.Roles.Values).ToList();

            foreach (var read in model.Editors.SelectMany(editor => editor.Reads.Values).Distinct())
            {
                model.Fields.Should().Contain(field => field.Name == read);
            }

            claimed.Should().NotContain(["dataSourceId", "statusId"]);
            model.Fields.Single(field => field.Name == "dataSourceId").Editor.Should().BeNull();
        }

        [Fact]
        public void EveryEditorRegistersWithoutAFailure()
        {
            registry.Failures.Should().BeEmpty();
        }

        [Theory]
        [MemberData(nameof(WithEditors))]
        public void EveryClaimedFieldIsMarkedWithItsEditorAndNoFieldIsClaimedTwice(string area)
        {
            var model = Model(area);
            var claimed = model.Editors.SelectMany(editor => editor.Roles.Values).ToList();

            claimed.Should().OnlyHaveUniqueItems();

            foreach (var editor in model.Editors)
            {
                foreach (var property in editor.Roles.Values)
                {
                    model.Fields.Single(field => field.Name == property).Editor.Should().Be(editor.Kind);
                }
            }
        }

        [Theory]
        [MemberData(nameof(WithEditors))]
        public void ABuilderCapableRuleTypeCarriesAllFourRolesAndACoderOnlyTypeJustTheCoder(string area)
        {
            foreach (var editor in Model(area).Editors.Where(editor => editor.Kind == "ruleBuilder"))
            {
                var builderCapable = (RuleParseType)editor.ParseType!.Value is RuleParseType.GatewayRule
                    or RuleParseType.AbstractionRule or RuleParseType.ActivationRule;

                editor.Roles.Keys.Should().Contain("coder");
                editor.Roles.Keys.OrderBy(role => role, StringComparer.Ordinal).Should().Equal(
                    (builderCapable ? builderRoles : ["coder"]).OrderBy(role => role, StringComparer.Ordinal));
            }
        }

        [Theory]
        [MemberData(nameof(WithEditors))]
        public void AnEditorIsGivenItsContextByTheParentKeyOfItsRecord(string area)
        {
            var model = Model(area);

            foreach (var editor in model.Editors)
            {
                model.Keys.Parent.Should().Be(editor.Kind switch
                {
                    "ruleBuilder" or "ruleTools" or "exhaustiveDataset" or "exhaustiveFilter" or "aggregationParameters"
                        or "outcome" =>
                        "entityAnalysisModelId",
                    "datasource" => "visualisationRegistryId",
                    _ => "caseWorkflowId"
                });
            }
        }

        [Fact]
        public void TheAbstractionRuleCarriesTheParametersOfEveryCatalogueFunction()
        {
            var model = Model("EntityAnalysisModelAbstractionRule");
            var editor = model.Editors.Should().ContainSingle(e => e.Kind == "aggregationParameters").Subject;

            editor.Roles.Should().Equal(new Dictionary<string, string>
                { ["parameters"] = "searchFunctionParameters" });
            editor.Reads.Should().Equal(new Dictionary<string, string> { ["function"] = "searchFunctionTypeId" });

            model.Fields.Single(field => field.Name == "searchFunctionParameters").Editor.Should()
                .Be("aggregationParameters");
            model.Fields.Single(field => field.Name == "searchFunctionTypeId").Editor.Should().BeNull();

            var offered = model.Fields.Single(field => field.Name == "searchFunctionTypeId").Options
                .Select(option => Convert.ToInt32(option.Value)).ToList();

            editor.ParameterSets.Select(set => set.Value).Should().BeSubsetOf(offered)
                .And.BeEquivalentTo(Jube.Analytics.Aggregation.AggregationCatalogue.Entries.Select(e => e.Id));

            var trimmed = editor.ParameterSets.Single(set => set.Value == 19);

            trimmed.Parameters.Should().ContainSingle().Which.Should().BeEquivalentTo(new
            {
                Name = "trimFraction", Kind = "number", Default = 0.1, Minimum = 0d, Maximum = 0.5,
                MinimumIsExclusive = false, MaximumIsExclusive = true
            }, options => options.ExcludingMissingMembers());

            editor.ParameterSets.Single(set => set.Value == 23).Parameters.Single().Kind.Should().Be("boolean");
            editor.ParameterSets.Single(set => set.Value == 45).Parameters.Single().Kind.Should().Be("integer");
            editor.ParameterSets.Single(set => set.Value == 24).Parameters.Should().BeEmpty();
        }

        [Fact]
        public void OnlyTheAggregationParametersEditorCarriesParameterSets()
        {
            registry.Areas.SelectMany(area => Model(area).Editors)
                .Where(editor => editor.Kind != "aggregationParameters")
                .Should().OnlyContain(editor => editor.ParameterSets.Count == 0);
        }

        [Fact]
        public void AFieldLevelEditorAttributeNamesOnlyAComponentTheFormCannotDraw()
        {
            var named = typeof(FormEndpointAttribute).Assembly.GetTypes()
                .SelectMany(type => type.GetProperties())
                .Select(property => (Property: property, Editor: property
                    .GetCustomAttributes(typeof(EditorAttribute), false)
                    .Cast<EditorAttribute>().FirstOrDefault()))
                .Where(pair => pair.Editor != null)
                .Select(pair => $"{pair.Property.DeclaringType!.Name}.{pair.Property.Name}={pair.Editor!.Component}")
                .ToList();

            named.Should().BeEmpty(
                "a component that edits several properties is declared once on the class, not on each property");
        }

        [Theory]
        [MemberData(nameof(Areas))]
        public void EveryFieldEditorIsOneTheRendererKnows(string area)
        {
            Model(area).Fields.Where(field => field.Editor != null)
                .Select(field => field.Editor!)
                .Where(editor => !knownFieldEditors.Contains(editor))
                .Should().BeEmpty($"{area} must not name an editor nobody renders");
        }
    }
}