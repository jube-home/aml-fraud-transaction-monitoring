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

using Jube.AskJooby.Planning.Models;
using Jube.AskJooby.Settings;

namespace Jube.AskJooby.Planning
{
    public static class PlanningOptionsFactory
    {
        public static PlanningOptions From(AskJoobySettingsSnapshot settings)
        {
            return new PlanningOptions(
                Enum.IsDefined((PlanMode)settings.Int32("AskJoobyPlanMode"))
                    ? (PlanMode)settings.Int32("AskJoobyPlanMode")
                    : PlanMode.Advisory,
                settings.Int32("AskJoobyMaxReplansPerTurn"),
                settings.Int32("AskJoobyPlanMaxSteps"),
                Enum.IsDefined((AnchorMode)settings.Int32("AskJoobyAnchorMode"))
                    ? (AnchorMode)settings.Int32("AskJoobyAnchorMode")
                    : AnchorMode.Always,
                settings.Int32("AskJoobyAnchorEveryModelCalls"),
                settings.Int32("AskJoobyAnchorMaxAskCharacters"),
                settings.Int32("AskJoobyChildAskCharacters"),
                settings.Flag("AskJoobyPlanningCallThinking"));
        }
    }
}
