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

using Jube.Service.Agent.Models;
using Jube.Service.Repository.VisualisationRegistryDatasource;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddVisualisationRegistryDatasource(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "VisualisationRegistryDatasourceList", OperationKind.Read, true, false,
                    "Lists Datasources for the caller's tenant, keyset-paged and capped.",
                    VisualisationRegistryDatasourceService.ListPermissions),
                new ServiceToolDescriptor(
                    "VisualisationRegistryDatasourceFilterFields", OperationKind.Read, true, false,
                    "Lists the fields a query builder JSON filter over Visualisation Registry Datasources may use.",
                    VisualisationRegistryDatasourceService.ListPermissions),
                new ServiceToolDescriptor(
                    "VisualisationRegistryDatasourceFilter", OperationKind.Read, true, false,
                    "Returns the Visualisation Registry Datasources matching query builder JSON, keyset-paged and capped.",
                    VisualisationRegistryDatasourceService.ListPermissions),
                new ServiceToolDescriptor(
                    "VisualisationRegistryDatasourceCount", OperationKind.Read, true, false,
                    "Counts the Visualisation Registry Datasources matching query builder JSON, optionally grouped by a field.",
                    VisualisationRegistryDatasourceService.ListPermissions),
                new ServiceToolDescriptor(
                    "VisualisationRegistryDatasourceGet", OperationKind.Read, true, false,
                    "Returns one Datasource by id, scoped to the caller's tenant.",
                    VisualisationRegistryDatasourceService.ReadPermissions),
                new ServiceToolDescriptor(
                    "VisualisationRegistryDatasourceGetByGuid", OperationKind.Read, true, false,
                    "Returns one Datasource by Guid, scoped to the caller's tenant.",
                    VisualisationRegistryDatasourceService.ReadPermissions),
                new ServiceToolDescriptor(
                    "VisualisationRegistryDatasourceGetByVisualisationRegistryId", OperationKind.Read, true,
                    false,
                    "Lists Datasources belonging to a given Visualisation Registry, scoped to the caller's tenant.",
                    VisualisationRegistryDatasourceService.ReadByParentPermissions),
                new ServiceToolDescriptor(
                    "VisualisationRegistryDatasourceGetByVisualisationRegistryIdActiveOnly", OperationKind.Read,
                    true, false,
                    "Lists the active Datasources belonging to a given Visualisation Registry when the caller holds a role granted on that Visualisation Registry.",
                    VisualisationRegistryDatasourceService.ReadByParentPermissions),
                new ServiceToolDescriptor(
                    "VisualisationRegistryDatasourceCreate", OperationKind.Write, false, false,
                    "Registers a Datasource under a Visualisation Registry in the caller's tenant, validating its SQL Command; calling twice creates two.",
                    VisualisationRegistryDatasourceService.WritePermissions),
                new ServiceToolDescriptor(
                    "VisualisationRegistryDatasourceValidate", OperationKind.Read, true, false,
                    "Validates a Visualisation Registry Datasource without saving it and returns every failure.",
                    VisualisationRegistryDatasourceService.WritePermissions),
                new ServiceToolDescriptor(
                    "VisualisationRegistryDatasourceIntrospect", OperationKind.Read, true, false,
                    "Reads the columns a Datasource's SQL Command would return, in order and with their types, without saving; a rejected command is reported with its reason.",
                    VisualisationRegistryDatasourceService.WritePermissions),
                new ServiceToolDescriptor(
                    "VisualisationRegistryDatasourceCheckSql", OperationKind.Read, true, false,
                    "Checks a Datasource's SQL Command against the permitted tables and columns without running or saving it and returns every finding.",
                    VisualisationRegistryDatasourceService.WritePermissions),
                new ServiceToolDescriptor(
                    "VisualisationRegistryDatasourceChartKinds", OperationKind.Read, true, false,
                    "Lists the chart kinds a Datasource can be drawn as and the column roles each one reads.",
                    VisualisationRegistryDatasourceService.ListPermissions),
                new ServiceToolDescriptor(
                    "VisualisationRegistryDatasourcePreview", OperationKind.Read, true, false,
                    "Runs a Datasource's SQL Command without saving and returns the card as the Visualisation page receives it: the drawn SVG chart, the rows only when the grid is on, and its state.",
                    VisualisationRegistryDatasourceService.WritePermissions),
                new ServiceToolDescriptor(
                    "VisualisationRegistryDatasourceUpdate", OperationKind.Write, true, false,
                    "Updates a Datasource in the caller's tenant by id, re-validating its SQL Command.",
                    VisualisationRegistryDatasourceService.WritePermissions),
                new ServiceToolDescriptor(
                    "VisualisationRegistryDatasourceUpdateLayout", OperationKind.Write, true, false,
                    "Arranges the tiles of a dashboard in one step, setting the grid position, size and order of each Datasource without touching its query or chart.",
                    VisualisationRegistryDatasourceService.WritePermissions),
                new ServiceToolDescriptor(
                    "VisualisationRegistryDatasourceDelete", OperationKind.Delete, true, true,
                    "Soft-deletes a Datasource in the caller's tenant by id.",
                    VisualisationRegistryDatasourceService.WritePermissions)
            ]);
        }
    }
}