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

namespace Jube.Process.Abstractions.Models
{
    public sealed class GuardedDefinition
    {
        internal GuardedDefinition(
            int tenantRegistryId, ProcessDefinitionKind kind, string name, string definitionKey, byte[] content,
            byte[] engineContent, string contentHash, int guardVersion, int? historyTimeToLiveDays,
            IReadOnlyList<string> topics,
            IReadOnlyList<string> calledDefinitionKeys, IReadOnlyList<string> decisionKeys)
        {
            TenantRegistryId = tenantRegistryId;
            Kind = kind;
            Name = name;
            DefinitionKey = definitionKey;
            Content = content;
            EngineContent = engineContent;
            ContentHash = contentHash;
            GuardVersion = guardVersion;
            HistoryTimeToLiveDays = historyTimeToLiveDays;
            Topics = topics;
            CalledDefinitionKeys = calledDefinitionKeys;
            DecisionKeys = decisionKeys;
        }

        public int TenantRegistryId { get; }
        public ProcessDefinitionKind Kind { get; }
        public string Name { get; }
        public string DefinitionKey { get; }
        public byte[] Content { get; }
        public byte[] EngineContent { get; }
        public string ContentHash { get; }
        public int GuardVersion { get; }
        public int? HistoryTimeToLiveDays { get; }
        public IReadOnlyList<string> Topics { get; }
        public IReadOnlyList<string> CalledDefinitionKeys { get; }
        public IReadOnlyList<string> DecisionKeys { get; }
    }
}