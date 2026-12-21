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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.CaseKeyJournal
{
    [Description("One same-day transaction.")]
    [MessagePackObject]
    public class CaseKeyJournalAroundRowDto
    {
        [Description("The archive id of the transaction.")]
        [Key(0)]
        public long Id { get; set; }

        [Description("The transaction's reference date (UTC).")]
        [Key(1)]
        public DateTimeOffset? ReferenceDate { get; set; }

        [Description("The response elevation the transaction was given.")]
        [Key(2)]
        public double ResponseElevation { get; set; }

        [Description("How many activations the transaction raised that the caller may see.")]
        [Key(3)]
        public int ActivationCount { get; set; }

        [Description("Names of the activations the transaction raised, as far as the caller may see them.")]
        [Key(4)]
        public string Activations { get; set; } = string.Empty;
    }
}