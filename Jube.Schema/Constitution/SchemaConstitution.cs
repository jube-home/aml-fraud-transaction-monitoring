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

using System.Diagnostics;
using System.Reflection;
using Jube.Schema.Constitution.Models;
using Jube.Schema.Poco;
using Jube.Schema.Poco.Models;
using Jube.Schema.Rendering;

namespace Jube.Schema.Constitution
{
    public static class SchemaConstitution
    {
        public static ConstitutionResult Constitute(Assembly data, CancellationToken cancellationToken)
        {
            var timings = new Dictionary<string, double>();
            var watch = Stopwatch.StartNew();

            cancellationToken.ThrowIfCancellationRequested();

            var description = PocoSchemaReader.Read(data);

            timings["read"] = watch.Elapsed.TotalMilliseconds;
            watch.Restart();

            var joined = SchemaPocoJoin.Join(description, PocoReader.Read(data));

            timings["join"] = watch.Elapsed.TotalMilliseconds;
            watch.Restart();

            cancellationToken.ThrowIfCancellationRequested();

            var pages = SchemaPageBuilder.Build(joined);

            timings["render"] = watch.Elapsed.TotalMilliseconds;

            return new ConstitutionResult(description, joined, pages, timings);
        }

        public static JoinedSchema Join(Assembly data)
        {
            return SchemaPocoJoin.Join(PocoSchemaReader.Read(data), PocoReader.Read(data));
        }
    }
}
