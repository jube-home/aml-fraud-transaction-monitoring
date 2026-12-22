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

namespace Jube.Data.Query.GetByVisualisationRegistryDatasourceCommandExecutionQuery
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using Reporting.Check;
    using log4net;
    using Naming;
    using Reporting;
    using Repository;

    public class GetByVisualisationRegistryDatasourceCommandExecutionQuery(
        DbContext dbContext,
        string user,
        ILog log,
        string reportConnectionString = null)
    {
        public async Task<List<IDictionary<string, object>>> ExecuteAsync(int id,
            Dictionary<string, object> parametersByName, IReadOnlyDictionary<string, string> allowedTables = null,
            CancellationToken token = default)
        {
            var visualisationRegistryDatasourceRepository =
                new VisualisationRegistryDatasourceRepository(dbContext, user);

            var visualisationRegistryDatasource =
                await visualisationRegistryDatasourceRepository.GetByIdActiveOnlyAsync(id, token);

            if (visualisationRegistryDatasource.VisualisationRegistryId != null)
            {
                var visualisationRegistryParameterRepository =
                    new VisualisationRegistryParameterRepository(dbContext, user);

                var visualisationRegistryParameters =
                    await visualisationRegistryParameterRepository.GetByVisualisationRegistryIdOrderByIdAsync(
                        visualisationRegistryDatasource.VisualisationRegistryId.Value, token);

                foreach (var visualisationRegistryParameter in visualisationRegistryParameters)
                {
                    var cleanName = TokenName.Escape(visualisationRegistryParameter.Name);

                    if (!parametersByName.ContainsKey(cleanName))
                    {
                        var defaultString = visualisationRegistryParameter.DefaultValue;

                        switch (visualisationRegistryParameter.DataTypeId)
                        {
                            case 1:
                            {
                                parametersByName.Add(cleanName, defaultString ?? string.Empty);
                                break;
                            }
                            case 2:
                            {
                                if (int.TryParse(defaultString, NumberStyles.Integer, CultureInfo.InvariantCulture,
                                        out var intValue))
                                {
                                    parametersByName.Add(cleanName, intValue);
                                }

                                break;
                            }
                            case 3:
                            {
                                if (double.TryParse(defaultString, NumberStyles.Float, CultureInfo.InvariantCulture,
                                        out var doubleValue))
                                {
                                    parametersByName.Add(cleanName, doubleValue);
                                }

                                break;
                            }
                            case 4:
                            {
                                if (int.TryParse(defaultString, NumberStyles.Integer, CultureInfo.InvariantCulture,
                                        out var days))
                                {
                                    parametersByName.Add(cleanName, DateTime.UtcNow.AddDays((double)days * -1));
                                }

                                break;
                            }
                            case 5:
                            {
                                if (byte.TryParse(defaultString, NumberStyles.Integer, CultureInfo.InvariantCulture,
                                        out var byteValue))
                                {
                                    parametersByName.Add(cleanName, byteValue);
                                }

                                break;
                            }
                        }
                    }
                }
            }

            await SqlPreflight.AssertAsync(visualisationRegistryDatasource.Command,
                reportConnectionString ?? dbContext.ConnectionString, allowedTables,
                parametersByName, token).ConfigureAwait(false);

            using var postgres = new Postgres(reportConnectionString ?? dbContext.ConnectionString, log,
                allowedTables == null, consumer: "DashboardRows");

            if (allowedTables == null)
            {
                return await postgres.ExecuteByNamedParametersAsync(visualisationRegistryDatasource.Command,
                    parametersByName, token).ConfigureAwait(false);
            }

            return await postgres.ExecuteWithTableTokenSwitchByNamedParametersAsync(
                    visualisationRegistryDatasource.Command, parametersByName, allowedTables, token)
                .ConfigureAwait(false);
        }
    }
}