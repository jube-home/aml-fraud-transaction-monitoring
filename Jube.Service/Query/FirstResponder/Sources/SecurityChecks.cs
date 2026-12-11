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
    public static class SecurityChecks
    {
        public const string Source = "Security";

        public static AggregateCheckSource Create()
        {
            return new AggregateCheckSource(Source, FirstResponderFamily.Security, "security events", false,
            [
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("WafAttack", "CreatedDate", ["\"Instance\""],
                        [
                            new FirstResponderMeasure("attacks", FirstResponderMeasureKind.Count)
                        ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Security.WafAttacks", FirstResponderFamily.Security,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 50, "count",
                                "The firewall is rejecting a lot of traffic",
                                "The number of requests the web application firewall matched on a node in the window."),
                            m => m.Of("attacks"))
                    ]),
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("UserLogin", "CreatedDate", [],
                        [
                            new FirstResponderMeasure("failed", FirstResponderMeasureKind.CountWhere, "\"Failed\" = 1")
                        ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Security.FailedLogins", FirstResponderFamily.Security,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 20, "count",
                                "Many sign-ins failed",
                                "The number of sign-ins that failed in the window."),
                            m => m.Of("failed"))
                    ]),
                new FirstResponderAggregateBinding(
                    new FirstResponderAggregate("UploadScanEvent", "CreatedDate", ["\"Instance\""],
                        [
                            new FirstResponderMeasure("unreachable", FirstResponderMeasureKind.CountWhere,
                                "\"SourceId\" = 11"),
                            new FirstResponderMeasure("unscanned", FirstResponderMeasureKind.CountWhere,
                                "\"SourceId\" <> 11 AND \"OutcomeId\" IN (4, 5, 6, 7)"),
                            new FirstResponderMeasure("infected", FirstResponderMeasureKind.CountWhere,
                                "\"SourceId\" <> 11 AND \"OutcomeId\" IN (2, 3)")
                        ]),
                    [
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Security.UploadScannerUnreachable", FirstResponderFamily.Security,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "The upload scanner did not answer. Uploads are being refused.",
                                "The number of probes of the upload scanner that failed on a node in the window."),
                            m => m.Of("unreachable")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Security.UploadsRefusedUnscanned", FirstResponderFamily.Security,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "Uploads were refused because they could not be scanned",
                                "The number of uploads refused on a node in the window because the scanner was unavailable, too slow, in error, or the content was too large for it."),
                            m => m.Of("unscanned")),
                        new FirstResponderCheckBinding(
                            new FirstResponderCheck("Security.UploadsRefusedInfected", FirstResponderFamily.Security,
                                FirstResponderSeverity.Alert, FirstResponderComparison.Above, 0, "count",
                                "The malware scan rejected uploads",
                                "The number of uploads a node refused in the window because the scanner found a threat or blocked the content."),
                            m => m.Of("infected"))
                    ])
            ], false);
        }
    }
}
