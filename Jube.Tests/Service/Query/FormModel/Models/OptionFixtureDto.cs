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
using System.ComponentModel;
using System.Runtime.Serialization;
using FluentValidation;
using Jube.Dto.Forms;

namespace Jube.Test.Service.Query.FormModel.Models
{
    [FormEndpoint("OptionFixture")]
    public sealed class OptionFixtureDto
    {
        [FormField(Widget = "select")]
        [Options(typeof(FormModelOptionNumbers))]
        public int Number { get; set; }

        [FormField(Widget = "radio")]
        [Options(typeof(FormModelOptionNumbers), FormModelOptionNumbers.One, FormModelOptionNumbers.Three)]
        public byte? Subset { get; set; }

        [FormField(Widget = "radio")]
        [Options(typeof(FormModelOptionLetters), FormModelOptionLetters.Alpha, FormModelOptionLetters.Beta)]
        public string? Text { get; set; }

        [FormField(Widget = "radio")]
        [Options(typeof(FormModelOptionLetters))]
        public char Character { get; set; }

        [FormField(Widget = "radio")]
        [Options(typeof(FormModelOptionNumbers), "Nope")]
        public int Unknown { get; set; }
    }
}
