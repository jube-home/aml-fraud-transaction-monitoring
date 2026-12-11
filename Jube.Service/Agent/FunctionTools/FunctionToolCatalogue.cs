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

using System.ComponentModel;
using System.Reflection;
using Jube.Service.Agent.FunctionTools.Models;
using Jube.Service.Agent.Models;

namespace Jube.Service.Agent.FunctionTools
{
    public static class FunctionToolCatalogue
    {
        private static readonly Lazy<IReadOnlyList<FunctionToolDescriptor>> all = new(() =>
        {
            var descriptors = Discover(typeof(FunctionToolCatalogue).Assembly);

            FunctionToolGroupIcons.Register(descriptors);

            return descriptors;
        });

        public static IReadOnlyList<FunctionToolDescriptor> All => all.Value;

        public static IReadOnlyList<FunctionToolDescriptor> Discover(Assembly assembly)
        {
            return
            [
                .. from type in assembly.GetTypes().OrderBy(t => t.FullName, StringComparer.Ordinal)
                let toolGroup = type.GetCustomAttribute<FunctionToolGroupAttribute>(false)
                where toolGroup is not null
                from method in type
                    .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static |
                                BindingFlags.DeclaredOnly)
                    .OrderBy(m => m.MetadataToken)
                let tool = method.GetCustomAttribute<FunctionToolAttribute>(false)
                where tool is not null
                select new FunctionToolDescriptor(
                    toolGroup.Name,
                    toolGroup.Description,
                    type,
                    method,
                    tool.Name,
                    method.GetCustomAttribute<DescriptionAttribute>(false)?.Description ?? string.Empty)
            ];
        }
    }
}
