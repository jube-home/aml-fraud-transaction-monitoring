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

namespace Jube.Dto.Repository.AskJoobyPromptAddition
{
    [MessagePackObject]
    public class AskJoobyPromptAdditionListDto
    {
        [Description("The tenant the additions belong to.")]
        [Key(0)]
        public int TenantRegistryId { get; set; }

        [Description("True when the caller holds the permission to change prompt additions.")]
        [Key(1)]
        public bool CanWrite { get; set; }

        [Description("True when the caller is a landlord, who may view and edit the additions of any tenant.")]
        [Key(2)]
        public bool Landlord { get; set; }

        [Description("The short fingerprint of the active additions, the same value recorded on every run that started under them. Null when none is active.")]
        [Key(3)]
        public string? Hash { get; set; }

        [Description("The most characters one addition may hold.")]
        [Key(4)]
        public int MaximumBodyCharacters { get; set; }

        [Description("The most characters a Description may hold.")]
        [Key(5)]
        public int MaximumDescriptionCharacters { get; set; }

        [Description("The most active additions a tenant may hold.")]
        [Key(6)]
        public int MaximumActive { get; set; }

        [Description("The most characters all the active additions of a tenant may hold between them.")]
        [Key(7)]
        public int MaximumTotalCharacters { get; set; }

        [Description("The characters held by the active additions now.")]
        [Key(8)]
        public int ActiveCharacters { get; set; }

        [Description("The scopes an addition can be given: All, Narrative, Triage and each agent's system name.")]
        [Key(9)]
        public List<string> Scopes { get; set; } = [];

        [Description("The additions of the tenant, in the order they are rendered.")]
        [Key(10)]
        public List<AskJoobyPromptAdditionViewDto> Additions { get; set; } = [];
    }
}
