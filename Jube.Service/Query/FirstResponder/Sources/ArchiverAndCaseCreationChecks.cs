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

using Jube.Data.Query.GetFirstResponderAggregateObservationsQuery.Models;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder.Models;

namespace Jube.Service.Query.FirstResponder.Sources
{
    public static class ArchiverAndCaseCreationChecks
    {
        public const string Source = "ArchiverAndCaseCreation";

        public static AggregateCheckSource Create()
        {
            return new AggregateCheckSource(Source, FirstResponderFamily.ArchiverAndCaseCreation,
                "archiver and case creation counters", false,
                [
                    new FirstResponderAggregateBinding(
                        new FirstResponderAggregate("ArchiverWarning", "CreatedDate",
                            ["\"Instance\"", "\"EntityAnalysisModelName\""],
                            [
                                new FirstResponderMeasure("warnings", FirstResponderMeasureKind.Count)
                            ]),
                        [
                            new FirstResponderCheckBinding(
                                new FirstResponderCheck("ArchiverAndCaseCreation.ArchiverWarnings",
                                    FirstResponderFamily.ArchiverAndCaseCreation,
                                    FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                    "The archiver logged slow stages",
                                    "The number of times a stage of archiving the transactions of a model took longer than its warning threshold in the window."),
                                m => m.Of("warnings"))
                        ]),
                    new FirstResponderAggregateBinding(
                        new FirstResponderAggregate("ArchiverStagePerformanceCounter", "CreatedDate",
                            ["\"Instance\"", "\"StageId\"::text"],
                            [
                                new FirstResponderMeasure("maximum", FirstResponderMeasureKind.Maximum,
                                    "\"MaxMicroseconds\"")
                            ]),
                        [
                            new FirstResponderCheckBinding(
                                new FirstResponderCheck("ArchiverAndCaseCreation.ArchiverStageMaximumMilliseconds",
                                    FirstResponderFamily.ArchiverAndCaseCreation,
                                    FirstResponderSeverity.Alert, FirstResponderComparison.Above, 10000, "milliseconds",
                                    "An archiver stage was very slow",
                                    "The longest a stage of the archiver took on a node in the window. The subject is the node and the number of the stage."),
                                m => m.Of("maximum") / 1000d)
                        ]),
                    new FirstResponderAggregateBinding(
                        new FirstResponderAggregate("CaseCreationWarning", "CreatedDate", ["\"Instance\""],
                        [
                            new FirstResponderMeasure("warnings", FirstResponderMeasureKind.Count)
                        ]),
                        [
                            new FirstResponderCheckBinding(
                                new FirstResponderCheck("ArchiverAndCaseCreation.CaseCreationWarnings",
                                    FirstResponderFamily.ArchiverAndCaseCreation,
                                    FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                    "Case creation logged slow stages",
                                    "The number of times a stage of creating a case took longer than its warning threshold on a node in the window."),
                                m => m.Of("warnings"))
                        ]),
                    new FirstResponderAggregateBinding(
                        new FirstResponderAggregate("CaseCreationStagePerformanceCounter", "CreatedDate",
                            ["\"Instance\"", "\"StageId\"::text"],
                            [
                                new FirstResponderMeasure("maximum", FirstResponderMeasureKind.Maximum,
                                    "\"MaxMicroseconds\"")
                            ]),
                        [
                            new FirstResponderCheckBinding(
                                new FirstResponderCheck("ArchiverAndCaseCreation.CaseCreationStageMaximumMilliseconds",
                                    FirstResponderFamily.ArchiverAndCaseCreation,
                                    FirstResponderSeverity.Alert, FirstResponderComparison.Above, 10000, "milliseconds",
                                    "A case creation stage was very slow",
                                    "The longest a stage of creating a case took on a node in the window. The subject is the node and the number of the stage."),
                                m => m.Of("maximum") / 1000d)
                        ])
                ], false);
        }
    }
}