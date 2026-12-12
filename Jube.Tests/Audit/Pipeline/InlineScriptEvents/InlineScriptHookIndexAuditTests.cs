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

using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.Data.Repository.Models;
using Jube.Engine.Attributes.Events;
using Jube.Engine.InlineScriptEvents;
using Jube.Test.Engine.InlineScriptEvents;
using Xunit;

namespace Jube.Test.Audit.Pipeline.InlineScriptEvents
{
    [Trait("Category", "Unit")]
    public sealed class InlineScriptHookIndexAuditTests
    {
        private static Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models
            .EntityAnalysisModelInlineScript.EntityAnalysisModelInlineScript Hook(string name, int priority)
        {
            return InlineScriptEventTestHost.Script(name, $$"""
                                                                [StageEvent(Stage = InvokeStage.Gateway, Phase = EventPhase.After, Priority = {{priority}})]
                                                                public Task<bool> Run(Context context, InlineScriptEvent e) { return Task.FromResult(true); }
                                                            """);
        }

        [Fact]
        public void HooksOnTheSameStageAreReturnedInPriorityOrderAndAScriptAddedLaterRebuildsTheIndex()
        {
            var context = InlineScriptEventTestHost.NewContext(null, Hook("Late", 2), Hook("Early", 1));

            var first = InlineScriptHookIndex.Of(context).For(InvokeStage.Gateway, EventPhase.After);

            context.Snapshot.EntityAnalysisModelInlineScripts.Add(Hook("Third", 3));
            context.hookIndex = null;
            var second = InlineScriptHookIndex.Of(context).For(InvokeStage.Gateway, EventPhase.After);

            first.Select(h => h.Priority).Should().Equal(1, 2);
            second.Select(h => h.Priority).Should().Equal(1, 2, 3);
        }

        [Fact]
        public void ASettingOfFalseForTheEventsYieldsTheEmptyIndexWithNoHooks()
        {
            var context = InlineScriptEventTestHost.NewContext(
                new Dictionary<string, string> { ["EnableInlineScriptEvents"] = "False" }, Hook("Off", 1));

            var index = InlineScriptHookIndex.Of(context);

            index.Should().BeSameAs(InlineScriptHookIndex.Empty);
            index.Any.Should().BeFalse();
        }
    }
}