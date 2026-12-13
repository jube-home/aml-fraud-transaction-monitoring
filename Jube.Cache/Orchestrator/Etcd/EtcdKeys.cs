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

using System.Text.RegularExpressions;

namespace Jube.Cache.Orchestrator.Etcd
{
    public sealed partial class EtcdKeys
    {
        private const string Root = "/jube/resp-orchestrator/";

        public EtcdKeys(string clusterName)
        {
            if (clusterName == null || !ClusterNamePattern().IsMatch(clusterName))
            {
                throw new ArgumentException("The cluster name is not valid.", nameof(clusterName));
            }

            Prefix = $"{Root}{clusterName}/";
        }

        public string Prefix { get; }

        public string Leader => Prefix + "leader";

        public string State => Prefix + "state";

        public string ObserversPrefix => Prefix + "observers/";

        public string DepartedPrefix => Prefix + "departed/";

        public string Observer(string instance)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(instance);

            return ObserversPrefix + instance;
        }

        public string Departed(string instance)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(instance);

            return DepartedPrefix + instance;
        }

        [GeneratedRegex(@"\A[A-Za-z0-9_-]{1,64}\z")]
        private static partial Regex ClusterNamePattern();
    }
}