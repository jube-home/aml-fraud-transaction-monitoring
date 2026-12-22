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

using Jube.Data.Context;
using Jube.Data.Query.GetFirstResponderAggregateLastSampleDateQuery;
using Jube.Data.Query.GetFirstResponderAggregateObservationsQuery;
using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder.Interfaces;
using Jube.Service.Query.FirstResponder.Models;
using Newtonsoft.Json.Linq;

namespace Jube.Service.Query.FirstResponder.Sources
{
    public sealed class AggregateCheckSource : IFirstResponderCheckSource
    {
        public static readonly TimeSpan CurrentStateTolerance = TimeSpan.FromMinutes(5);

        private readonly bool alwaysSampled;
        private readonly FirstResponderAggregateBinding? freshness;

        public AggregateCheckSource(string name, FirstResponderFamily family, string what, bool alwaysSampled,
            IReadOnlyList<FirstResponderAggregateBinding> bindings, bool sampled = true)
        {
            Name = name;
            this.alwaysSampled = alwaysSampled;
            Bindings = bindings;
            freshness = sampled ? bindings.FirstOrDefault(f => !f.CurrentStateOnly) : null;

            var all = bindings.SelectMany(s => s.Checks).Select(s => s.Check).ToList();

            if (freshness is not null)
            {
                all.Add(FirstResponderSourceChecks.Freshness(name, family, what));
            }

            all.Add(FirstResponderSourceChecks.Failed(name, family, what));
            Checks = all;
        }

        public string Name { get; }

        public IReadOnlyList<FirstResponderCheck> Checks { get; }

        public IReadOnlyList<FirstResponderAggregateBinding> Bindings { get; }

        public static IReadOnlyDictionary<string, double?> Measures(string? json)
        {
            var values = new Dictionary<string, double?>(StringComparer.Ordinal);

            if (string.IsNullOrWhiteSpace(json))
            {
                return values;
            }

            foreach (var property in JObject.Parse(json).Properties())
            {
                values[property.Name] = property.Value.Type is JTokenType.Float or JTokenType.Integer
                    ? property.Value.Value<double>()
                    : null;
            }

            return values;
        }

        public static IReadOnlyList<FirstResponderObservation> Observe(FirstResponderAggregateBinding binding,
            IEnumerable<GetFirstResponderAggregateObservationsQueryDto> rows)
        {
            return
            [
                .. from row in rows
                let measures = Measures(row.Measures)
                from check in binding.Checks
                let value = check.Value(measures)
                where value is not null && !double.IsNaN(value.Value) && !double.IsInfinity(value.Value)
                select new FirstResponderObservation(check.Check.Key, row.Subject, value.Value, row.Samples)
            ];
        }

        public async Task<IReadOnlyList<FirstResponderObservation>> ObserveAsync(DbContext dbContext,
            FirstResponderWindow window, CancellationToken token = default)
        {
            var observations = new List<FirstResponderObservation>();
            var current = (DateTime.UtcNow - window.To).Duration() <= CurrentStateTolerance;

            foreach (var binding in Bindings)
            {
                if (binding.CurrentStateOnly && !current)
                {
                    continue;
                }

                var rows = await new GetFirstResponderAggregateObservationsQuery(dbContext)
                    .ExecuteAsync(binding.Aggregate, window.From, window.To, token).ConfigureAwait(false);

                observations.AddRange(Observe(binding, rows));
            }

            if (freshness is null)
            {
                return observations;
            }

            var last = await new GetFirstResponderAggregateLastSampleDateQuery(dbContext)
                .ExecuteAsync(freshness.Aggregate, window.To, token).ConfigureAwait(false);

            var observation = FirstResponderSourceChecks.FreshnessObservation(Name, last.LastSampleDate, window,
                alwaysSampled);

            if (observation is not null)
            {
                observations.Add(observation);
            }

            return observations;
        }
    }
}