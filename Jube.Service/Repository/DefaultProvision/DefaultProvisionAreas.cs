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

using Jube.Dto.Options;
using Jube.Resources;
using Jube.Service.Repository.DefaultProvision.Models;
using Jube.Service.Repository.ProcessDefinition;

namespace Jube.Service.Repository.DefaultProvision
{
    public static class DefaultProvisionAreas
    {
        private static readonly DefaultProvisionAreaDefinition[] registered =
        [
            new(DefaultArea.Visualisation, [93], [28, 31], typeof(DefaultVisualisationResources),
                "VisualisationRegistry"),
            new(DefaultArea.Process, [94],
                [ProcessDefinitionService.AuthorPermission, ProcessDefinitionService.ApprovePermission],
                typeof(DefaultProcessResources), "ProcessDefinition"),
            new(DefaultArea.Role, [95], [34, 36], typeof(DefaultRoleResources), "RoleRegistry",
                DefaultRoleProvisionGuard.EnsureAsync),
            new(DefaultArea.WorkingCalendar, [96], [85], typeof(DefaultWorkingCalendarResources),
                "WorkingCalendar")
        ];

        private static readonly DefaultArea[] notYetRegistered = [];

        public static IReadOnlyList<DefaultProvisionAreaDefinition> Registered => registered;

        public static IReadOnlyList<DefaultArea> NotYetRegistered => notYetRegistered;

        public static IReadOnlyCollection<DefaultArea> RegisteredAreas => [.. registered.Select(s => s.Area)];

        public static IReadOnlyList<int> ProvisionPermissions =>
            [.. registered.SelectMany(s => s.ProvisionPermissions).Distinct().Order()];

        public static IReadOnlyList<int> StatePermissions =>
            [.. registered.SelectMany(s => s.ProvisionPermissions.Concat(s.ReadPermissions)).Distinct().Order()];

        public static IReadOnlyList<int> ProvisionPermissionsOf(DefaultArea area)
        {
            return [.. Of(area).ProvisionPermissions.Distinct().Order()];
        }

        public static IReadOnlyList<int> StatePermissionsOf(DefaultArea area)
        {
            var definition = Of(area);

            return [.. definition.ProvisionPermissions.Concat(definition.ReadPermissions).Distinct().Order()];
        }

        public static DefaultProvisionAreaDefinition? Find(int areaId)
        {
            return registered.FirstOrDefault(f => (int)f.Area == areaId);
        }

        private static DefaultProvisionAreaDefinition Of(DefaultArea area)
        {
            return registered.Single(s => s.Area == area);
        }
    }
}
