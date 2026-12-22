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

namespace Jube.Data.Extraction
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Models;

    public static class ExtractionSteps
    {
        private const ExtractionValueType Text = ExtractionValueType.Text;
        private const ExtractionValueType Number = ExtractionValueType.Number;
        private const ExtractionValueType Date = ExtractionValueType.Date;

        public static IReadOnlyDictionary<string, ExtractionStepDefinition> All { get; } =
            new ExtractionStepDefinition[]
            {
                new("add", Number, Number, ExtractionOperandKind.Operand),
                new("subtract", Number, Number, ExtractionOperandKind.Operand),
                new("multiply", Number, Number, ExtractionOperandKind.Operand),
                new("divide", Number, Number, ExtractionOperandKind.Operand),
                new("percent_of", Number, Number, ExtractionOperandKind.Operand),
                new("absolute", Number, Number, ExtractionOperandKind.None),
                new("round", Number, Number, ExtractionOperandKind.Digits),
                new("min_with", Number, Number, ExtractionOperandKind.Operand),
                new("max_with", Number, Number, ExtractionOperandKind.Operand),
                new("clamp", Number, Number, ExtractionOperandKind.Range),
                new("from_minor_units", Number, Number, ExtractionOperandKind.Digits),
                new("upper", Text, Text, ExtractionOperandKind.None),
                new("lower", Text, Text, ExtractionOperandKind.None),
                new("trim", Text, Text, ExtractionOperandKind.None),
                new("left", Text, Text, ExtractionOperandKind.Length),
                new("right", Text, Text, ExtractionOperandKind.Length),
                new("keep_last", Text, Text, ExtractionOperandKind.Length),
                new("replace", Text, Text, ExtractionOperandKind.Replacement),
                new("length", Text, Number, ExtractionOperandKind.None, 2),
                new("start_of_day", Date, Date, ExtractionOperandKind.None),
                new("start_of_month", Date, Date, ExtractionOperandKind.None),
                new("start_of_year", Date, Date, ExtractionOperandKind.None),
                new("hour_of_day", Date, Number, ExtractionOperandKind.None, 2),
                new("day_of_week", Date, Number, ExtractionOperandKind.None, 2),
                new("days_between", Date, Number, ExtractionOperandKind.Operand),
                new("hours_between", Date, Number, ExtractionOperandKind.Operand)
            }.ToDictionary(s => s.Operator, StringComparer.Ordinal);
    }
}