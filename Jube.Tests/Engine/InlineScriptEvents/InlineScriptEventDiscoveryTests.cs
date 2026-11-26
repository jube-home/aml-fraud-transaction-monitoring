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
using System.Linq;
using FluentAssertions;
using Jube.Data.Repository.Models;
using Jube.Engine.Attributes.Events;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models.EntityAnalysisModelInlineScript;
using Jube.Engine.InlineScriptEvents;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Engine.InlineScriptEvents
{
    [Trait("Category", "Unit")]
    public sealed class InlineScriptEventDiscoveryTests
    {
        private const string Header = """
                                      using System;
                                      using System.Threading.Tasks;
                                      using Jube.Data.Repository.Models;
                                      using Jube.Engine.Attributes.Events;
                                      using Jube.Engine.EntityAnalysisModelInvoke.Context;
                                      using Jube.Engine.EntityAnalysisModelInvoke.Models;
                                      using Jube.Engine.InlineScriptEvents;
                                      using Jube.Engine.Interfaces;

                                      """;

        private const string Execute = """

                                           public Task<bool> ExecuteAsync(Context context) { return Task.FromResult(false); }
                                       }
                                       """;

        private static EntityAnalysisModelInlineScript Compile(string members)
        {
            return InlineScriptTestCompiler.CompileValid(1,
                Header + "public class Hooks : IInlineScript\n{\n" + members + Execute);
        }

        [Fact]
        public void AMethodDecoratedWithAnEventAttributeBecomesAHook()
        {
            var script = Compile("""
                                     [AbstractionRuleEvent]
                                     public Task<bool> Cap(Context context, InlineScriptEvent<double> e) { return Task.FromResult(true); }
                                 """);

            script.HookErrors.Should().BeEmpty();

            var hook = script.Hooks.Should().ContainSingle().Subject;

            hook.Kind.Should().Be(InlineScriptEventKind.AbstractionRule);
            hook.Phase.Should().Be(EventPhase.After);
            hook.MethodName.Should().Be("Cap");
            hook.Script.Should().BeSameAs(script);
        }

        [Fact]
        public void OneClassCanCarryManyEventMethods()
        {
            var script = Compile("""
                                     [AbstractionRuleEvent]
                                     public Task<bool> One(Context context, InlineScriptEvent<double> e) { return Task.FromResult(true); }

                                     [GatewayRuleEvent(Phase = EventPhase.Before)]
                                     [ActivationRuleEvent]
                                     public Task<bool> Two(Context context, InlineScriptEvent<bool> e) { return Task.FromResult(true); }
                                 """);

            script.HookErrors.Should().BeEmpty();

            script.Hooks.Select(h => (h.Kind, h.Phase)).Should().BeEquivalentTo(
            [
                (InlineScriptEventKind.AbstractionRule, EventPhase.After),
                (InlineScriptEventKind.GatewayRule, EventPhase.Before),
                (InlineScriptEventKind.ActivationRule, EventPhase.After)
            ]);
        }

        [Fact]
        public void AMethodTakingOnlyTheContextIsAccepted()
        {
            var script = Compile("""
                                     [CreateCaseEvent]
                                     public Task<bool> Observe(Context context) { return Task.FromResult(true); }
                                 """);

            script.HookErrors.Should().BeEmpty();
            script.Hooks.Should().ContainSingle().Which.ArgumentType.Should().BeNull();
        }

        [Fact]
        public void AMethodTakingTheBaseEventArgumentIsAccepted()
        {
            var script = Compile("""
                                     [TtlCounterEvent]
                                     public Task<bool> Observe(Context context, InlineScriptEvent e) { return Task.FromResult(true); }
                                 """);

            script.HookErrors.Should().BeEmpty();
            script.Hooks.Should().ContainSingle().Which.ArgumentType.Should().Be<InlineScriptEvent>();
        }

        [Fact]
        public void AMethodWithTheWrongArgumentTypeIsRefused()
        {
            var script = Compile("""
                                     [AbstractionRuleEvent]
                                     public Task<bool> Cap(Context context, InlineScriptEvent<bool> e) { return Task.FromResult(true); }
                                 """);

            script.Hooks.Should().BeEmpty();

            script.HookErrors.Should().ContainSingle().Which.Should()
                .Contain("Cap").And.Contain("AbstractionRuleEvent").And.Contain("InlineScriptEvent<Double>");
        }

        [Fact]
        public void AMethodThatDoesNotReturnTaskOfBoolIsRefused()
        {
            var script = Compile("""
                                     [AbstractionRuleEvent]
                                     public Task Cap(Context context, InlineScriptEvent<double> e) { return Task.CompletedTask; }
                                 """);

            script.Hooks.Should().BeEmpty();
            script.HookErrors.Should().ContainSingle().Which.Should().Contain("must return Task<bool>");
        }

        [Fact]
        public void AGuidThatIsNotValidIsRefused()
        {
            var script = Compile("""
                                     [ActivationRuleEvent(Guid = "not-a-guid")]
                                     public Task<bool> Veto(Context context, InlineScriptEvent<bool> e) { return Task.FromResult(true); }
                                 """);

            script.Hooks.Should().BeEmpty();
            script.HookErrors.Should().ContainSingle().Which.Should().Contain("Guid that is not valid");
        }

        [Fact]
        public void AStageEventBeforeParseIsRefused()
        {
            var script = Compile("""
                                     [StageEvent(Stage = InvokeStage.Parse, Phase = EventPhase.Before)]
                                     public Task<bool> Early(Context context, InlineScriptEvent e) { return Task.FromResult(true); }
                                 """);

            script.Hooks.Should().BeEmpty();
            script.HookErrors.Should().ContainSingle().Which.Should().Contain("RequestEvent");
        }

        [Fact]
        public void AStageEventThatNamesNoStageIsRefused()
        {
            var script = Compile("""
                                     [StageEvent]
                                     public Task<bool> Anywhere(Context context, InlineScriptEvent e) { return Task.FromResult(true); }
                                 """);

            script.Hooks.Should().BeEmpty();
            script.HookErrors.Should().ContainSingle().Which.Should().Contain("does not name a Stage");
        }

        [Fact]
        public void AnEventWithOnePhaseIgnoresThePhaseItWasGiven()
        {
            var script = Compile("""
                                     [NotificationEvent(Phase = EventPhase.After)]
                                     public Task<bool> Reroute(Context context, InlineScriptEvent<Notification> e) { return Task.FromResult(true); }

                                     [CreateCaseEvent(Phase = EventPhase.Before)]
                                     public Task<bool> Rekey(Context context) { return Task.FromResult(true); }
                                 """);

            script.HookErrors.Should().BeEmpty();
            script.Hooks.Single(h => h.Kind == InlineScriptEventKind.Notification).Phase.Should().Be(EventPhase.Before);
            script.Hooks.Single(h => h.Kind == InlineScriptEventKind.CreateCase).Phase.Should().Be(EventPhase.After);
        }

        [Fact]
        public void TheGuidNamePriorityAndStageAreCarriedOntoTheHook()
        {
            var script = Compile("""
                                     [ActivationRuleEvent(Guid = "bc81ff60-3254-4f1a-9003-ecae5e114142", Name = "Velocity", Priority = 7)]
                                     public Task<bool> Veto(Context context, InlineScriptEvent<bool> e) { return Task.FromResult(true); }

                                     [StageEvent(Stage = InvokeStage.Gateway, Phase = EventPhase.Before)]
                                     public Task<bool> Timer(Context context, InlineScriptEvent e) { return Task.FromResult(true); }
                                 """);

            var rule = script.Hooks.Single(h => h.Kind == InlineScriptEventKind.ActivationRule);

            rule.Guid.Should().Be(Guid.Parse("bc81ff60-3254-4f1a-9003-ecae5e114142"));
            rule.Name.Should().Be("Velocity");
            rule.Priority.Should().Be(7);

            var stage = script.Hooks.Single(h => h.Kind == InlineScriptEventKind.Stage);

            stage.Stage.Should().Be(InvokeStage.Gateway);
            stage.Phase.Should().Be(EventPhase.Before);
        }

        [Fact]
        public void AVisualBasicMethodCanCarryAnEvent()
        {
            const string code = """
                                Imports System
                                Imports System.Threading.Tasks
                                Imports Jube.Engine.Attributes.Events
                                Imports Jube.Engine.EntityAnalysisModelInvoke.Context
                                Imports Jube.Engine.InlineScriptEvents
                                Imports Jube.Engine.Interfaces

                                Public Class Hooks
                                Implements IInlineScript
                                    <TtlCounterEvent(Name:="Declines", Phase:=EventPhase.Before)>
                                    Public Function Supply(context As Context, e As InlineScriptEvent(Of Double)) As Task(Of Boolean)
                                        e.Value = 3
                                        e.Cancel = True
                                        Return Task.FromResult(True)
                                    End Function

                                    Public Function ExecuteAsync(context As Context) As Task(Of Boolean) Implements IInlineScript.ExecuteAsync
                                        Return Task.FromResult(False)
                                    End Function
                                End Class
                                """;

            var script = InlineScriptTestCompiler.CompileValid(2, code, 1);

            script.HookErrors.Should().BeEmpty();

            var hook = script.Hooks.Should().ContainSingle().Subject;

            hook.Kind.Should().Be(InlineScriptEventKind.TtlCounter);
            hook.Phase.Should().Be(EventPhase.Before);
            hook.Name.Should().Be("Declines");
        }

        [Fact]
        public void TheExistingEventsOnExecuteAsyncAreNotHooks()
        {
            const string code = Header + """
                                         public class Legacy : IInlineScript
                                         {
                                             [PayloadEvent]
                                             [ResponseEvent]
                                             [ActivationRuleOverrideEvent(Priority = 1)]
                                             public Task<bool> ExecuteAsync(Context context) { return Task.FromResult(true); }
                                         }
                                         """;

            var script = InlineScriptTestCompiler.CompileValid(3, code);

            script.Hooks.Should().BeEmpty();
            script.HookErrors.Should().BeEmpty();
            script.EntityAnalysisModelInlineScriptEvents.Should().HaveCount(3);
        }

        [Fact]
        public void ANewEventCanSitOnExecuteAsyncBesideAnExistingOne()
        {
            const string code = Header + """
                                         public class Both : IInlineScript
                                         {
                                             [PayloadEvent]
                                             [StageEvent(Stage = InvokeStage.Activation)]
                                             public Task<bool> ExecuteAsync(Context context) { return Task.FromResult(true); }
                                         }
                                         """;

            var script = InlineScriptTestCompiler.CompileValid(4, code);

            script.EntityAnalysisModelInlineScriptEvents.Should().ContainSingle();
            script.Hooks.Should().ContainSingle().Which.Stage.Should().Be(InvokeStage.Activation);
        }

        [Fact]
        public void EveryEventKindHasADescriptorAndAnAttribute()
        {
            var attributes = typeof(InlineScriptEventAttribute).Assembly.GetTypes()
                .Where(t => !t.IsAbstract && typeof(InlineScriptEventAttribute).IsAssignableFrom(t))
                .Select(t => ((InlineScriptEventAttribute)Activator.CreateInstance(t)!).Kind)
                .ToList();

            attributes.Should().BeEquivalentTo(Enum.GetValues<InlineScriptEventKind>());
            InlineScriptEventCatalogue.All.Keys.Should().BeEquivalentTo(Enum.GetValues<InlineScriptEventKind>());
        }
    }
}
