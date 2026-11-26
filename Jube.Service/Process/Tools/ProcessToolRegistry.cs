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

using System.Reflection;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Agent.Models;
using Jube.Service.Agent.PageAgentToolBinder;
using Jube.Service.Process.Tools.Models;
using Microsoft.Extensions.AI;
using Catalogue = Jube.Service.Agent.ServiceToolCatalogue.ServiceToolCatalogue;

namespace Jube.Service.Process.Tools
{
    public sealed class ProcessToolRegistry : IProcessToolCatalogue
    {
        private static readonly Lazy<ProcessToolRegistry> defaultLazy = new(() => new ProcessToolRegistry());

        private readonly IReadOnlyDictionary<string, ProcessToolEntry> entries;

        private ProcessToolRegistry()
        {
            Classifications = Classify();

            var built = new List<ProcessToolEntry>();

            foreach (var classified in Classifications.Where(c => c.Classification != ProcessToolClassification.Refused))
            {
                built.Add(Build(classified));
            }

            built.AddRange(ProcessNativeTools.All);

            entries = built.ToDictionary(e => e.Name, StringComparer.Ordinal);

            Entries = built
                .OrderBy(e => ProcessToolGroups.Order.ToList().IndexOf(e.Group))
                .ThenBy(e => e.Title, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public static ProcessToolRegistry Default => defaultLazy.Value;

        public IReadOnlyList<ProcessToolClassificationEntry> Classifications { get; }

        public IReadOnlyList<ProcessToolEntry> Entries { get; }

        public ProcessToolSpec? Find(string toolName)
        {
            return entries.TryGetValue(toolName, out var entry)
                ? new ProcessToolSpec(entry.Name, entry.IsWrite,
                    [.. entry.Parameters.Select(p => new ProcessToolParameterSpec(p.Name, p.Required))])
                : null;
        }

        public ProcessToolEntry? Entry(string toolName)
        {
            return entries.GetValueOrDefault(toolName);
        }

        public static ProcessToolClassificationEntry Classify(ServiceToolDescriptor descriptor)
        {
            if (ProcessToolAllowList.Unbindable.Contains(descriptor.Name))
            {
                return new ProcessToolClassificationEntry(descriptor.Name, ProcessToolClassification.Refused,
                    ProcessToolAllowList.UnbindableReason);
            }

            if (descriptor.RequiresLandlord)
            {
                return new ProcessToolClassificationEntry(descriptor.Name, ProcessToolClassification.Refused,
                    ProcessToolAllowList.LandlordReason);
            }

            return descriptor.Kind switch
            {
                OperationKind.Read => new ProcessToolClassificationEntry(descriptor.Name,
                    ProcessToolClassification.Read, null),
                OperationKind.Write when ProcessToolAllowList.Writes.Contains(descriptor.Name) =>
                    new ProcessToolClassificationEntry(descriptor.Name, ProcessToolClassification.WriteAllowed, null),
                OperationKind.Write => new ProcessToolClassificationEntry(descriptor.Name,
                    ProcessToolClassification.Refused, ProcessToolAllowList.UnlistedWriteReason),
                _ => new ProcessToolClassificationEntry(descriptor.Name, ProcessToolClassification.Refused,
                    ProcessToolAllowList.DeleteReason)
            };
        }

        private static List<ProcessToolClassificationEntry> Classify()
        {
            var classified = Catalogue.All.Select(Classify).ToList();
            var known = classified.Select(c => c.Name).ToHashSet(StringComparer.Ordinal);

            classified.AddRange(ServiceOperationIndex.All.Keys.Where(name => !known.Contains(name)).Order(StringComparer.Ordinal)
                .Select(name => new ProcessToolClassificationEntry(name, ProcessToolClassification.Refused,
                    ProcessToolAllowList.ConversationOnlyReason)));

            return classified;
        }

        private static ProcessToolEntry Build(ProcessToolClassificationEntry classified)
        {
            var descriptor = Catalogue.All.Single(d => d.Name == classified.Name);
            var binding = ServiceOperationIndex.Get(classified.Name);

            var function = AIFunctionFactory.Create(binding.Method,
                _ => throw new InvalidOperationException("The catalogue only reads the schema."),
                new AIFunctionFactoryOptions { Name = classified.Name, ExcludeResultSchema = true });

            return new ProcessToolEntry(classified.Name, ProcessToolGroups.GroupOf(classified.Name),
                Title(classified.Name), descriptor.Description,
                classified.Classification == ProcessToolClassification.WriteAllowed, descriptor.RequiredPermissions,
                ProcessToolSchema.Parameters(function.JsonSchema), Output(binding.Method), null);
        }

        private static string Title(string name)
        {
            var text = ProcessToolGroups.Humanise(name);

            return char.ToUpperInvariant(text[0]) + text[1..];
        }

        private static string Output(MethodInfo method)
        {
            var type = method.ReturnType;

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Task<>))
            {
                type = type.GetGenericArguments()[0];
            }

            if (type == typeof(Task) || type == typeof(void))
            {
                return "Returns nothing.";
            }

            var isList = type.IsGenericType && type.GetGenericTypeDefinition() != typeof(Nullable<>)
                                            && typeof(System.Collections.IEnumerable).IsAssignableFrom(type);

            var element = isList ? type.GetGenericArguments()[0] : type;
            var name = element.Name.Replace("Dto", string.Empty, StringComparison.Ordinal);

            return isList
                ? $"Returns a list of {ProcessToolGroups.Humanise(name)} records, saved as JSON."
                : $"Returns {ProcessToolGroups.Humanise(name)} as JSON.";
        }
    }
}
