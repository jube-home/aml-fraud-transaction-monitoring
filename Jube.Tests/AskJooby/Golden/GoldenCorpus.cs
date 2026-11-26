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
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Jube.Test.AskJooby.Golden.Models;

namespace Jube.Test.AskJooby.Golden
{
    public static class GoldenCorpus
    {
        public const string RelativePath = "Jube.Tests/AskJooby/Golden/golden-asks.json";

        public static readonly JsonSerializerSettings Settings = new()
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            Formatting = Formatting.Indented
        };

        public static string RepositoryRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Jube.sln")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName ?? throw new InvalidOperationException("Jube.sln was not found above the test output.");
        }

        public static GoldenCorpusFile Load()
        {
            var path = Path.Combine(RepositoryRoot(), RelativePath);

            return JsonConvert.DeserializeObject<GoldenCorpusFile>(File.ReadAllText(path), Settings)
                   ?? throw new InvalidOperationException("The golden ask corpus is empty.");
        }
    }
}
